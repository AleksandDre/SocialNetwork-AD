namespace SocialNetwork.SocialGraph.Entities.Exceptions;

public sealed class DuplicateKeyException(string message, Exception innerException)
    : Exception(message, innerException);
