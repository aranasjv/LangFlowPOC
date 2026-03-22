using FluentValidation;
using Langflow.Automation.Application.Automation.Flows.Commands;

namespace Langflow.Automation.Application.Automation.Flows.Validators;

public sealed class CreateAutomationFlowCommandValidator : AbstractValidator<CreateAutomationFlowCommand>
{
    public CreateAutomationFlowCommandValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(120);

        RuleFor(request => request.Description)
            .MaximumLength(500)
            .When(request => !string.IsNullOrWhiteSpace(request.Description));
    }
}
