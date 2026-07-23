using SafetyOrbit.Web.Services.E2B;
namespace SafetyOrbit.Tests;
public class E2BExchangeServiceTests
{
 private static E2BExchangeService Service()=>new(null!,null!);
 [Fact]public void Parses_valid_icsr_identifiers(){var r=Service().Parse("""<MCCI_IN200100UV01><id root="MSG-1"/><subject><investigationEvent><id extension="CASE-1"/></investigationEvent></subject></MCCI_IN200100UV01>""");Assert.True(r.IsValid);Assert.Equal("MSG-1",r.MessageId);Assert.Equal("CASE-1",r.CaseNo);Assert.Equal("ICSR",r.MessageType);}
 [Fact]public void Rejects_dtd_to_prevent_xxe(){var r=Service().Parse("""<!DOCTYPE x [<!ENTITY e SYSTEM "file:///etc/passwd">]><x><id root="&e;"/></x>""");Assert.False(r.IsValid);Assert.Contains(r.Errors,x=>x.Contains("Invalid XML"));}
 [Fact]public void Parses_ack_target_and_code(){var r=Service().Parse("""<E2B_ACK><id root="ACK-1"/><acknowledgedMessageId value="MSG-1"/><acknowledgementCode code="AA"/><text>Accepted</text></E2B_ACK>""");Assert.True(r.IsValid);Assert.Equal("ACK",r.MessageType);Assert.Equal("MSG-1",r.AcknowledgedMessageId);Assert.Equal("AA",r.AcknowledgementCode);}
 [Fact]public void Rejects_ack_without_target(){var r=Service().Parse("""<E2B_ACK><id root="ACK-1"/></E2B_ACK>""");Assert.False(r.IsValid);}
}
