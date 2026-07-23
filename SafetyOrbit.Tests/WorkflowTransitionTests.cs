using SafetyOrbit.Domain.Enums;using SafetyOrbit.Domain.Identity;using SafetyOrbit.Web.Services.Workflow;
namespace SafetyOrbit.Tests;
public class WorkflowTransitionTests
{
 private readonly CaseWorkflowTransitionService _service=new();
 [Theory][InlineData(PvCaseStatus.DataEntryInProgress)][InlineData(PvCaseStatus.ReturnedToPvAssociate)][InlineData(PvCaseStatus.AdditionalInformationRequired)]public void Associate_can_submit_supported_states(PvCaseStatus status)=>Assert.True(_service.ValidateSubmit(AppRoles.PvAssociate,status).IsAllowed);
 [Fact]public void Associate_cannot_submit_closed_case()=>Assert.False(_service.ValidateSubmit(AppRoles.PvAssociate,PvCaseStatus.CaseClosed).IsAllowed);
 [Fact]public void Unknown_role_cannot_transition()=>Assert.False(_service.ValidateSubmit("Unknown",PvCaseStatus.DataEntryInProgress).IsAllowed);
}
