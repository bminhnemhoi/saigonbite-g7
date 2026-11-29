namespace SaigonBite.Business.Common;

// Raised when a business rule rejects a request. RuleId is the rule from the specification (BR1, A-07 ...),
// so the message on screen always names the rule that failed. Messages exist in English and Vietnamese (NFR3).
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string ruleId, string message, string? messageVi = null) : base(message)
    {
        RuleId = ruleId;
        MessageVi = messageVi ?? message;
    }

    public string RuleId { get; }
    public string MessageVi { get; }

    public string For(string language) => language == "vi" ? MessageVi : Message;
}

public class InvalidTransitionException : BusinessRuleException
{
    public InvalidTransitionException(string message, string messageVi) : base("BR15", message, messageVi) { }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

// The caller may not see or change this resource (FR35, NFR4).
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}
