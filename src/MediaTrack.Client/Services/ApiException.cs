namespace MediaTrack.Client.Services;

public sealed class ApiException(string message) : Exception(message);
