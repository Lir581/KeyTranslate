namespace KeyTranslate.Core;

public sealed class UserFacingException(string message, Exception? inner = null) : Exception(message, inner);
