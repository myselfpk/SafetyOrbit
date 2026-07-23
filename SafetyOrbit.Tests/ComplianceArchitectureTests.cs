using System.Reflection;using SafetyOrbit.Domain.Entities;using SafetyOrbit.Web.Controllers;using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;
namespace SafetyOrbit.Tests;
public class ComplianceArchitectureTests
{
 private static readonly Type[] RegulatedControllers=[typeof(E2BExchangeController),typeof(LiteratureController),typeof(ReconciliationController),typeof(AggregateReportsController),typeof(SignalsController),typeof(RegulatorySubmissionController)];
 [Fact]public void Regulated_controllers_require_authorization(){foreach(var type in RegulatedControllers)Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());}
 [Fact]public void Regulated_post_actions_require_antiforgery(){foreach(var type in RegulatedControllers)foreach(var method in type.GetMethods(BindingFlags.Instance|BindingFlags.Public).Where(m=>m.GetCustomAttribute<HttpPostAttribute>()!=null))Assert.True(method.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>()!=null,$"{type.Name}.{method.Name} lacks anti-forgery validation");}
 [Theory][InlineData(typeof(CaseRegulatorySubmission),"SignatureRecordHash")][InlineData(typeof(ReconciliationBatch),"ApprovalHash")][InlineData(typeof(AggregateSafetyReport),"ApprovalHash")][InlineData(typeof(SafetySignal),"ApprovalHash")]public void Signed_records_have_integrity_hash(Type type,string property)=>Assert.NotNull(type.GetProperty(property));
 [Theory][InlineData(typeof(CaseRegulatorySubmission),"SignedOnUtc")][InlineData(typeof(ReconciliationBatch),"ApprovedOnUtc")][InlineData(typeof(AggregateSafetyReport),"ApprovedOnUtc")][InlineData(typeof(SafetySignal),"ApprovedOnUtc")]public void Signed_records_have_utc_timestamp(Type type,string property)=>Assert.NotNull(type.GetProperty(property));
 [Fact]public void Audit_trail_captures_actor_and_timestamp(){Assert.NotNull(typeof(AuditTrail).GetProperty(nameof(AuditTrail.PerformedByUserId)));Assert.NotNull(typeof(AuditTrail).GetProperty(nameof(AuditTrail.PerformedOnUtc)));}
 [Fact]public void Audit_trail_has_integrity_hash()=>Assert.NotNull(typeof(AuditTrail).GetProperty(nameof(AuditTrail.IntegrityHash)));
}
