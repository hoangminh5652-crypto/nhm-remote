(() => {
  const toastEl = document.getElementById('toast');
  function toast(msg) {
    toastEl.textContent = msg;
    toastEl.classList.add('show');
    setTimeout(() => toastEl.classList.remove('show'), 1800);
  }

  async function api(path, options) {
    const res = await fetch(path, Object.assign({ headers: { 'Content-Type': 'application/json' } }, options));
    if (res.status === 401) {
      window.location.href = '/index.html';
      throw new Error('unauthorized');
    }
    return res;
  }

  // ---------------- Tabs ----------------
  const tabBtns = document.querySelectorAll('.tab-btn');
  const pages = document.querySelectorAll('.tab-page');
  tabBtns.forEach(btn => {
    btn.addEventListener('click', () => {
      tabBtns.forEach(b => b.classList.remove('active'));
      pages.forEach(p => p.classList.remove('active'));
      btn.classList.add('active');
      document.getElementById('page-' + btn.dataset.tab).classList.add('active');
      if (btn.dataset.tab === 'control') startStream(); else stopStream();
      if (btn.dataset.tab === 'log') loadLog();
      if (btn.dataset.tab === 'tasks') loadShortcuts();
    });
  });

  document.getElementById('btnLogout').addEventListener('click', async () => {
    await api('/api/auth/logout', { method: 'POST' });
    window.location.href = '/index.html';
  });

  // ---------------- Dashboard polling ----------------
  function fmtUptime(seconds) {
    const d = Math.floor(seconds / 86400);
    const h = Math.floor((seconds % 86400) / 3600);
    const m = Math.floor((seconds % 3600) / 60);
    let out = '';
    if (d > 0) out += d + ' ngay ';
    out += h + ' gio ' + m + ' phut';
    return out;
  }

  async function pollStatus() {
    try {
      const res = await api('/api/status');
      const s = await res.json();
      document.getElementById('statCpu').textContent = s.cpuPercent.toFixed(0) + '%';
      document.getElementById('barCpu').style.width = Math.min(100, s.cpuPercent) + '%';

      document.getElementById('statRam').textContent = `${s.ramUsedGb} / ${s.ramTotalGb} GB`;
      document.getElementById('barRam').style.width = s.ramTotalGb ? Math.min(100, (s.ramUsedGb / s.ramTotalGb) * 100) + '%' : '0%';

      if (s.diskFreeGb != null) {
        document.getElementById('statDisk').textContent = `${s.diskFreeGb} / ${s.diskTotalGb} GB`;
        const used = s.diskTotalGb - s.diskFreeGb;
        document.getElementById('barDisk').style.width = Math.min(100, (used / s.diskTotalGb) * 100) + '%';
      } else {
        document.getElementById('statDisk').textContent = 'Khong ro';
      }

      document.getElementById('statBattery').textContent = s.batteryPercent != null
        ? `${s.batteryPercent}% ${s.charging ? '(dang sac)' : ''}` : 'Khong co pin (PC)';

      document.getElementById('statTemp').textContent = s.cpuTempC != null ? `${s.cpuTempC}°C` : 'Khong ro';
      document.getElementById('statNet').textContent = `↑${s.netUpKBps} / ↓${s.netDownKBps} KB/s`;
      document.getElementById('statUptime').textContent = fmtUptime(s.uptimeSeconds);
      document.getElementById('statTailscale').textContent = s.tailscaleIp || 'Chua ket noi Tailscale';

      document.getElementById('statusDot').style.background = '#22c55e';

      const privacyBtn = document.getElementById('btnPrivacy');
      privacyBtn.classList.toggle('privacy-on', s.privacyEnabled);
      privacyBtn.textContent = s.privacyEnabled ? 'Che do rieng tu (DANG BAT)' : 'Che do rieng tu';
    } catch (e) {
      document.getElementById('statusDot').style.background = '#ef4444';
    }
  }
  pollStatus();
  setInterval(pollStatus, 3000);

  // ---------------- Screen stream + input (WebSocket) ----------------
  const screenImg = document.getElementById('screenImg');
  const screenWrap = document.getElementById('screenWrap');
  const screenSelect = document.getElementById('screenSelect');
  let ws = null;
  let streaming = false;
  let currentScreen = 0;

  function currentStreamUrl() {
    return `/api/stream.mjpg?screen=${currentScreen}&t=${Date.now()}`;
  }

  async function loadScreenList() {
    try {
      const res = await api('/api/screens');
      const screens = await res.json();
      screenSelect.innerHTML = '';
      screens.forEach(s => {
        const opt = document.createElement('option');
        opt.value = s.index;
        opt.textContent = `Man hinh ${s.index + 1}${s.primary ? ' (chinh)' : ''} - ${s.width}x${s.height}`;
        screenSelect.appendChild(opt);
      });
      if (screens.length <= 1) {
        screenSelect.style.display = 'none';
      } else {
        screenSelect.style.display = '';
      }
    } catch (e) { /* bo qua, van dung man hinh 0 mac dinh */ }
  }

  screenSelect.addEventListener('change', () => {
    currentScreen = parseInt(screenSelect.value, 10) || 0;
    if (streaming) screenImg.src = currentStreamUrl();
  });

  function startStream() {
    loadScreenList();
    if (streaming) return;
    streaming = true;
    screenImg.src = currentStreamUrl();
    connectWs();
  }

  function stopStream() {
    streaming = false;
    screenImg.src = '';
    if (ws) { try { ws.close(); } catch (e) {} ws = null; }
  }

  document.getElementById('btnRefreshStream').addEventListener('click', () => {
    screenImg.src = currentStreamUrl();
  });

  function connectWs() {
    const proto = window.location.protocol === 'https:' ? 'wss' : 'ws';
    ws = new WebSocket(`${proto}://${window.location.host}/ws/input`);
    ws.onclose = () => { if (streaming) setTimeout(connectWs, 1500); };
  }

  function sendWs(obj) {
    if (ws && ws.readyState === WebSocket.OPEN) ws.send(JSON.stringify(obj));
  }

  function posToPercent(clientX, clientY) {
    const rect = screenImg.getBoundingClientRect();
    const x = Math.min(1, Math.max(0, (clientX - rect.left) / rect.width));
    const y = Math.min(1, Math.max(0, (clientY - rect.top) / rect.height));
    return { x, y };
  }

  // Bo cu chi cham chuan nhu cac app remote desktop (TeamViewer/AnyDesk):
  //   - Cham 1 ngon, nha ra khong di chuyen       -> click trai
  //   - Giu 1 ngon ~0.5s khong di chuyen            -> click phai
  //   - Keo 1 ngon (di chuyen qua nguong)           -> di chuyen con tro
  //   - Keo 2 ngon                                   -> cuon trang
  // Ngon tay cham man hinh luon rung nhe vai pixel du nguoi dung tuong la dung yen, nen
  // can nguong toi thieu truoc khi tinh la "da di chuyen", neu khong se khong bao gio
  // click duoc va long-press cung khong bao gio kich hoat.
  const MOVE_THROTTLE_MS = 33; // ~30 lan/giay
  const MOVE_THRESHOLD_PX = 8; // di chuyen duoi nguong nay van tinh la 1 cai cham
  const LONG_PRESS_MS = 500;
  const SCROLL_STEP_PX = 18; // vuot ngang nay (theo pixel man hinh) tinh la 1 nac cuon

  const activePointers = new Map(); // pointerId -> {x, y}
  let dragging = false;       // dang theo doi cu chi 1 ngon (click/giu/keo)
  let moved = false;
  let longPressFired = false;
  let startClientX = 0;
  let startClientY = 0;
  let lastMoveSentAt = 0;
  let longPressTimer = null;

  let scrollMode = false;     // dang trong cu chi cuon 2 ngon
  let scrollLastY = 0;

  function clearLongPressTimer() {
    if (longPressTimer) { clearTimeout(longPressTimer); longPressTimer = null; }
  }

  function averagePointerY() {
    const pts = Array.from(activePointers.values());
    return pts.reduce((sum, p) => sum + p.y, 0) / pts.length;
  }

  function startSingleFingerGesture(e) {
    dragging = true;
    moved = false;
    longPressFired = false;
    startClientX = e.clientX;
    startClientY = e.clientY;
    const { x, y } = posToPercent(e.clientX, e.clientY);
    sendWs({ type: 'move', x, y, screen: currentScreen });
    lastMoveSentAt = Date.now();

    clearLongPressTimer();
    longPressTimer = setTimeout(() => {
      if (!dragging || moved || activePointers.size !== 1) return;
      longPressFired = true;
      sendWs({ type: 'click', button: 'right' });
      toast('Chuot phai');
      if (navigator.vibrate) { try { navigator.vibrate(25); } catch (err) { /* bo qua */ } }
    }, LONG_PRESS_MS);
  }

  function cancelSingleFingerGesture() {
    dragging = false;
    moved = false;
    clearLongPressTimer();
  }

  screenWrap.addEventListener('pointerdown', (e) => {
    e.preventDefault();
    try { screenWrap.setPointerCapture(e.pointerId); } catch (err) { /* bo qua */ }
    activePointers.set(e.pointerId, { x: e.clientX, y: e.clientY });

    if (activePointers.size === 1) {
      startSingleFingerGesture(e);
    } else if (activePointers.size === 2) {
      // Chuyen sang che do cuon 2 ngon: huy moi click/keo 1 ngon dang cho.
      cancelSingleFingerGesture();
      scrollMode = true;
      scrollLastY = averagePointerY();
    } else {
      // Tu 3 ngon tro len: khong ho tro, bo qua de tranh hanh vi la.
      cancelSingleFingerGesture();
      scrollMode = false;
    }
  });

  screenWrap.addEventListener('pointermove', (e) => {
    if (!activePointers.has(e.pointerId)) return;
    activePointers.set(e.pointerId, { x: e.clientX, y: e.clientY });
    e.preventDefault();

    if (scrollMode && activePointers.size === 2) {
      const avgY = averagePointerY();
      const deltaPx = avgY - scrollLastY;
      if (Math.abs(deltaPx) >= SCROLL_STEP_PX) {
        // Vuot len (deltaPx am) = cuon xuong noi dung ben duoi, giong cuon tu nhien tren dien thoai.
        sendWs({ type: 'scroll', delta: deltaPx < 0 ? -60 : 60 });
        scrollLastY = avgY;
      }
      return;
    }

    if (dragging && activePointers.size === 1) {
      const dist = Math.hypot(e.clientX - startClientX, e.clientY - startClientY);
      if (dist > MOVE_THRESHOLD_PX) {
        moved = true;
        clearLongPressTimer();
      }

      const now = Date.now();
      if (now - lastMoveSentAt < MOVE_THROTTLE_MS) return;
      lastMoveSentAt = now;
      const { x, y } = posToPercent(e.clientX, e.clientY);
      sendWs({ type: 'move', x, y, screen: currentScreen });
    }
  });

  function endPointer(e) {
    const wasScrolling = scrollMode;
    const hadSingleGesture = dragging;
    activePointers.delete(e.pointerId);

    if (activePointers.size === 0) {
      if (wasScrolling) {
        scrollMode = false;
      } else if (hadSingleGesture) {
        dragging = false;
        clearLongPressTimer();
        const { x, y } = posToPercent(e.clientX, e.clientY);
        sendWs({ type: 'move', x, y, screen: currentScreen });
        if (!moved && !longPressFired) {
          sendWs({ type: 'click', button: 'left' });
        }
      }
    } else {
      // Con lai 1 ngon sau khi vua cuon 2 ngon: khong tu dong chuyen sang click,
      // tranh bam nham khi nguoi dung chi dang nhac bot 1 ngon ra.
      cancelSingleFingerGesture();
      scrollMode = false;
    }
  }

  screenWrap.addEventListener('pointerup', endPointer);
  screenWrap.addEventListener('pointercancel', endPointer);

  screenWrap.addEventListener('contextmenu', (e) => {
    e.preventDefault();
    const { x, y } = posToPercent(e.clientX, e.clientY);
    sendWs({ type: 'move', x, y, screen: currentScreen });
    sendWs({ type: 'click', button: 'right' });
  });

  document.getElementById('btnLeftClick').addEventListener('click', () => sendWs({ type: 'click', button: 'left' }));
  document.getElementById('btnRightClick').addEventListener('click', () => sendWs({ type: 'click', button: 'right' }));
  document.getElementById('btnScrollUp').addEventListener('click', () => sendWs({ type: 'scroll', delta: 120 }));
  document.getElementById('btnScrollDown').addEventListener('click', () => sendWs({ type: 'scroll', delta: -120 }));
  document.getElementById('btnCad').addEventListener('click', () => { sendWs({ type: 'cad' }); toast('Da gui Ctrl+Alt+Del'); });

  document.getElementById('btnPrivacy').addEventListener('click', async () => {
    const res = await api('/api/privacy');
    const s = await res.json();
    await api(`/api/privacy/${s.enabled ? 'off' : 'on'}`, { method: 'POST' });
    toast(s.enabled ? 'Da tat che do rieng tu' : 'Da bat che do rieng tu');
  });

  const hiddenKeyboardInput = document.getElementById('hiddenKeyboardInput');
  document.getElementById('btnKeyboard').addEventListener('click', () => {
    hiddenKeyboardInput.style.opacity = '0';
    hiddenKeyboardInput.focus();
  });

  const VK_MAP = {
    Enter: 13, Backspace: 8, Tab: 9, Escape: 27, ArrowLeft: 37, ArrowUp: 38,
    ArrowRight: 39, ArrowDown: 40, Delete: 46, ' ': 32
  };
  hiddenKeyboardInput.addEventListener('keydown', (e) => {
    if (VK_MAP[e.key] !== undefined) {
      e.preventDefault();
      sendWs({ type: 'key', vk: VK_MAP[e.key], down: true });
      sendWs({ type: 'key', vk: VK_MAP[e.key], down: false });
    }
  });
  hiddenKeyboardInput.addEventListener('input', () => {
    const text = hiddenKeyboardInput.value;
    if (text) sendWs({ type: 'text', text });
    hiddenKeyboardInput.value = '';
  });

  // ---------------- Tasks ----------------
  document.querySelectorAll('.action-btn').forEach(btn => {
    btn.addEventListener('click', async () => {
      const action = btn.dataset.action;
      try {
        switch (action) {
          case 'lock': await api('/api/power/lock', { method: 'POST' }); toast('Da khoa man hinh'); break;
          case 'sleep': await api('/api/power/sleep', { method: 'POST' }); toast('Dang vao che do ngu'); break;
          case 'restart':
            if (confirm('Khoi dong lai may tinh ngay bay gio?')) { await api('/api/power/restart', { method: 'POST' }); toast('Dang khoi dong lai...'); }
            break;
          case 'shutdown':
            if (confirm('Tat may tinh ngay bay gio?')) { await api('/api/power/shutdown', { method: 'POST' }); toast('Dang tat may...'); }
            break;
          case 'volume-up': await api('/api/volume/up', { method: 'POST' }); break;
          case 'volume-down': await api('/api/volume/down', { method: 'POST' }); break;
          case 'volume-mute': await api('/api/volume/mute', { method: 'POST' }); toast('Da tat/mo tieng'); break;
          case 'gamepad-disable': await api('/api/gamepad/disable', { method: 'POST' }); toast('Da gui lenh tat tay cam gan san'); break;
          case 'gamepad-enable': await api('/api/gamepad/enable', { method: 'POST' }); toast('Da gui lenh bat lai tay cam gan san'); break;
          case 'screenshot':
            window.open('/api/screenshot.png', '_blank');
            break;
        }
      } catch (e) { toast('Co loi xay ra'); }
    });
  });

  document.getElementById('btnSchedule').addEventListener('click', async () => {
    const minutes = parseInt(document.getElementById('scheduleMinutes').value, 10);
    if (!minutes || minutes < 1) { toast('Nhap so phut hop le'); return; }
    await api('/api/power/schedule', { method: 'POST', body: JSON.stringify({ minutes }) });
    toast(`Da hen tat may sau ${minutes} phut`);
  });
  document.getElementById('btnCancelSchedule').addEventListener('click', async () => {
    await api('/api/power/cancel-schedule', { method: 'POST' });
    toast('Da huy hen gio tat may');
  });

  document.getElementById('btnGetClipboard').addEventListener('click', async () => {
    const res = await api('/api/clipboard');
    const data = await res.json();
    document.getElementById('clipboardText').value = data.text || '';
  });
  document.getElementById('btnSetClipboard').addEventListener('click', async () => {
    const text = document.getElementById('clipboardText').value;
    await api('/api/clipboard', { method: 'POST', body: JSON.stringify({ text }) });
    toast('Da gui vao clipboard cua PC');
  });

  async function loadShortcuts() {
    const res = await api('/api/shortcuts');
    const items = await res.json();
    const list = document.getElementById('shortcutList');
    list.innerHTML = '';
    items.forEach(item => {
      const row = document.createElement('div');
      row.className = 'shortcut-item';
      row.innerHTML = `<span>${item.name}</span>`;
      const btnWrap = document.createElement('div');

      const btnLaunch = document.createElement('button');
      btnLaunch.textContent = 'Mo';
      btnLaunch.className = 'secondary';
      btnLaunch.style.marginRight = '6px';
      btnLaunch.addEventListener('click', async () => {
        await api(`/api/shortcuts/${item.id}/launch`, { method: 'POST' });
        toast(`Dang mo ${item.name}`);
      });

      const btnDelete = document.createElement('button');
      btnDelete.textContent = 'Xoa';
      btnDelete.className = 'danger';
      btnDelete.addEventListener('click', async () => {
        await api(`/api/shortcuts/${item.id}`, { method: 'DELETE' });
        loadShortcuts();
      });

      btnWrap.appendChild(btnLaunch);
      btnWrap.appendChild(btnDelete);
      row.appendChild(btnWrap);
      list.appendChild(row);
    });
  }

  document.getElementById('btnAddShortcut').addEventListener('click', async () => {
    const name = document.getElementById('shortcutName').value.trim();
    const path = document.getElementById('shortcutPath').value.trim();
    if (!name || !path) { toast('Nhap day du ten va duong dan'); return; }
    await api('/api/shortcuts', { method: 'POST', body: JSON.stringify({ name, path }) });
    document.getElementById('shortcutName').value = '';
    document.getElementById('shortcutPath').value = '';
    loadShortcuts();
  });

  // ---------------- Login log ----------------
  async function loadLog() {
    const res = await api('/api/loginlog');
    const items = await res.json();
    const list = document.getElementById('logList');
    list.innerHTML = '';
    if (!items.length) {
      list.innerHTML = '<div style="color:var(--text-dim); padding:12px;">Chua co lan dang nhap nao.</div>';
      return;
    }
    items.forEach(item => {
      const row = document.createElement('div');
      row.className = 'log-entry ' + (item.success ? 'success' : 'fail');
      const time = new Date(item.time).toLocaleString('vi-VN');
      row.innerHTML = `<span>${item.ip}</span><span>${item.success ? 'Thanh cong' : 'Sai mat khau'} - ${time}</span>`;
      list.appendChild(row);
    });
  }
})();
