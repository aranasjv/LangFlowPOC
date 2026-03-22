using FluentValidation;
using Langflow.Automation.Application.Automation.Flows.Commands;

namespace Langflow.Automation.Application.Automation.Flows.Validators;

public sealed class CloneAutomationFlowCommandValidator : AbstractValidator<CloneAutomationFlowCommand>
{
    public CloneAutomationFlowCommandValidator()
    {
        RuleFor(request => request.TemplateFlowId)
            .NotEmpty();

        RuleFor(request => request.Name)
            .MaximumLength(120)
            .When(request => !string.IsNullOrWhiteSpace(request.Name));

        RuleFor(request => request.Description)
            .MaximumLength(500)
            .When(request => !string.IsNullOrWhiteSpace(request.Description));
    }
}
