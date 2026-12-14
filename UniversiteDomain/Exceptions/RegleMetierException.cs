namespace UniversiteDomain.Exceptions;

public class RegleMetierException(string message) : Exception(message)
{
}

public sealed class EntiteIntrouvableException(string message) : RegleMetierException(message)
{
}

public sealed class DoublonException(string message) : RegleMetierException(message)
{
}

public sealed class ValeurMetierInvalideException(string message) : RegleMetierException(message)
{
}
