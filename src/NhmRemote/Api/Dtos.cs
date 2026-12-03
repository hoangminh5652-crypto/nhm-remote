namespace NhmRemote.Api;

public record LoginRequest(string Password);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record TextRequest(string Text);
public record ScheduleRequest(int Minutes);
public record AddShortcutRequest(string Name, string Path);
public record InputMessage(
    string Type,
    double? X,
    double? Y,
    string? Button,
    int? Delta,
    ushort? Vk,
    bool? Down,
    string? Text,
    ushort[]? Keys,
    int? Screen
);
