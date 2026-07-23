using SafetyOrbit.Domain.Enums;

namespace SafetyOrbit.Web.Services.Workflow;

public interface ICaseWorkflowTransitionService
{
    WorkflowTransitionValidationResult ValidateSubmit(string roleName, PvCaseStatus currentStatus);
    WorkflowTransitionValidationResult ValidateReturn(string roleName, PvCaseStatus currentStatus);
}
