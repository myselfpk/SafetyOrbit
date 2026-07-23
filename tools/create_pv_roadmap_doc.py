from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.section import WD_SECTION
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.style import WD_STYLE_TYPE
from pathlib import Path

OUT = Path('docs/SafetyOrbit_Enterprise_Implementation_Roadmap.docx')
OUT.parent.mkdir(parents=True, exist_ok=True)

BLUE = '2E74B5'; DARK = '1F4D78'; NAVY = '0B2545'; GRAY = '5B6573'
LIGHT = 'F2F4F7'; PALE = 'E8EEF5'; GREEN = 'E7F4EA'; GOLD = 'FFF4D6'; RED = 'FCE8E6'; WHITE='FFFFFF'

doc = Document()
sec = doc.sections[0]
sec.page_width, sec.page_height = Inches(8.5), Inches(11)
sec.top_margin = sec.bottom_margin = sec.left_margin = sec.right_margin = Inches(1)
sec.header_distance = sec.footer_distance = Inches(.492)

styles = doc.styles
normal = styles['Normal']; normal.font.name='Calibri'; normal.font.size=Pt(11)
normal._element.rPr.rFonts.set(qn('w:ascii'),'Calibri'); normal._element.rPr.rFonts.set(qn('w:hAnsi'),'Calibri')
normal.paragraph_format.space_after=Pt(6); normal.paragraph_format.line_spacing=1.10
for name,size,color,before,after in [('Title',28,NAVY,0,8),('Subtitle',14,GRAY,0,12),('Heading 1',16,BLUE,16,8),('Heading 2',13,BLUE,12,6),('Heading 3',12,DARK,8,4)]:
    s=styles[name]; s.font.name='Calibri'; s.font.size=Pt(size); s.font.color.rgb=RGBColor.from_string(color)
    s._element.rPr.rFonts.set(qn('w:ascii'),'Calibri'); s._element.rPr.rFonts.set(qn('w:hAnsi'),'Calibri')
    s.paragraph_format.space_before=Pt(before); s.paragraph_format.space_after=Pt(after)
    if name!='Subtitle': s.font.bold=True

if 'Callout' not in styles:
    cs=styles.add_style('Callout',WD_STYLE_TYPE.PARAGRAPH)
    cs.font.name='Calibri'; cs.font.size=Pt(11); cs.font.color.rgb=RGBColor.from_string(NAVY)
    cs.paragraph_format.space_before=Pt(6); cs.paragraph_format.space_after=Pt(10)
    cs.paragraph_format.left_indent=Inches(.18); cs.paragraph_format.right_indent=Inches(.18)

def shade(cell, fill):
    tcPr=cell._tc.get_or_add_tcPr(); shd=tcPr.find(qn('w:shd'))
    if shd is None: shd=OxmlElement('w:shd'); tcPr.append(shd)
    shd.set(qn('w:fill'),fill)

def cell_margins(cell, top=80, start=120, bottom=80, end=120):
    tc=cell._tc; tcPr=tc.get_or_add_tcPr(); tcMar=tcPr.first_child_found_in('w:tcMar')
    if tcMar is None: tcMar=OxmlElement('w:tcMar'); tcPr.append(tcMar)
    for tag,val in [('top',top),('start',start),('bottom',bottom),('end',end)]:
        node=tcMar.find(qn('w:'+tag))
        if node is None: node=OxmlElement('w:'+tag); tcMar.append(node)
        node.set(qn('w:w'),str(val)); node.set(qn('w:type'),'dxa')

def set_cell_text(cell,text,bold=False,color=None,size=9.5):
    cell.text=''; p=cell.paragraphs[0]; p.paragraph_format.space_after=Pt(0); p.paragraph_format.line_spacing=1.05
    r=p.add_run(str(text)); r.bold=bold; r.font.name='Calibri'; r.font.size=Pt(size)
    r._element.rPr.rFonts.set(qn('w:ascii'),'Calibri'); r._element.rPr.rFonts.set(qn('w:hAnsi'),'Calibri')
    if color: r.font.color.rgb=RGBColor.from_string(color)
    cell.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER; cell_margins(cell)

def table(headers, rows, widths, header_fill=PALE, font_size=9.2):
    t=doc.add_table(rows=1,cols=len(headers)); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    t.style='Table Grid'
    for i,(h,w) in enumerate(zip(headers,widths)):
        t.columns[i].width=Inches(w); t.cell(0,i).width=Inches(w); shade(t.cell(0,i),header_fill); set_cell_text(t.cell(0,i),h,True,NAVY,font_size)
    trPr=t.rows[0]._tr.get_or_add_trPr(); tblHeader=OxmlElement('w:tblHeader'); tblHeader.set(qn('w:val'),'true'); trPr.append(tblHeader)
    for ridx,row in enumerate(rows):
        cells=t.add_row().cells
        for i,(value,w) in enumerate(zip(row,widths)):
            cells[i].width=Inches(w); set_cell_text(cells[i],value,False,None,font_size)
            if ridx%2: shade(cells[i],'FAFBFC')
    tPr=t._tbl.tblPr; tblW=tPr.find(qn('w:tblW')); tblW.set(qn('w:w'),'9360'); tblW.set(qn('w:type'),'dxa')
    tblInd=OxmlElement('w:tblInd'); tblInd.set(qn('w:w'),'120'); tblInd.set(qn('w:type'),'dxa'); tPr.append(tblInd)
    doc.add_paragraph().paragraph_format.space_after=Pt(2)
    return t

def add_bullet(text, level=0):
    p=doc.add_paragraph(style='List Bullet' if level==0 else 'List Bullet 2')
    p.paragraph_format.left_indent=Inches(.5+.25*level); p.paragraph_format.first_line_indent=Inches(-.25)
    p.paragraph_format.space_after=Pt(5); p.paragraph_format.line_spacing=1.167
    p.add_run(text); return p

def add_num(text):
    p=doc.add_paragraph(style='List Number'); p.paragraph_format.left_indent=Inches(.5); p.paragraph_format.first_line_indent=Inches(-.25)
    p.paragraph_format.space_after=Pt(6); p.paragraph_format.line_spacing=1.167; p.add_run(text); return p

def callout(label,text,fill=PALE):
    p=doc.add_paragraph(style='Callout'); p.paragraph_format.space_after=Pt(10)
    pPr=p._p.get_or_add_pPr(); shd=OxmlElement('w:shd'); shd.set(qn('w:fill'),fill); pPr.append(shd)
    r=p.add_run(label+'  '); r.bold=True; r.font.color.rgb=RGBColor.from_string(NAVY); p.add_run(text)

def page_break(): doc.add_page_break()

def header_footer(section):
    hp=section.header.paragraphs[0]; hp.text='SAFETYORBIT | ENTERPRISE PHARMACOVIGILANCE ROADMAP'; hp.alignment=WD_ALIGN_PARAGRAPH.LEFT
    for r in hp.runs: r.font.size=Pt(8.5); r.font.color.rgb=RGBColor.from_string(GRAY); r.bold=True
    fp=section.footer.paragraphs[0]; fp.alignment=WD_ALIGN_PARAGRAPH.RIGHT
    r=fp.add_run('Confidential - Implementation Planning  |  Page '); r.font.size=Pt(8); r.font.color.rgb=RGBColor.from_string(GRAY)
    fld=OxmlElement('w:fldSimple'); fld.set(qn('w:instr'),'PAGE'); fp._p.append(fld)

header_footer(sec)

# Cover
doc.add_paragraph().paragraph_format.space_after=Pt(54)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER; r=p.add_run('SAFETYORBIT'); r.bold=True; r.font.size=Pt(13); r.font.color.rgb=RGBColor.from_string(BLUE)
p=doc.add_paragraph(style='Title'); p.alignment=WD_ALIGN_PARAGRAPH.CENTER; p.add_run('Enterprise Pharmacovigilance\nImplementation Roadmap')
p=doc.add_paragraph(style='Subtitle'); p.alignment=WD_ALIGN_PARAGRAPH.CENTER; p.add_run('What will be implemented, how it will work, and the value it will create')
doc.add_paragraph().paragraph_format.space_after=Pt(34)
callout('Purpose', 'SafetyOrbit ko current core PV application se scalable, inspection-ready aur globally configurable safety platform mein develop karne ke liye controlled implementation blueprint.', PALE)
table(['Document item','Details'],[
    ('Prepared for','SafetyOrbit Product and Implementation Team'),('Document type','Strategic product roadmap and implementation blueprint'),
    ('Version','1.0'),('Date','23 July 2026'),('Status','Planning baseline - phased execution recommended')],[1.65,4.85],font_size=10)
doc.add_paragraph().paragraph_format.space_after=Pt(58)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER; r=p.add_run('CONFIDENTIAL'); r.bold=True; r.font.size=Pt(9); r.font.color.rgb=RGBColor.from_string(GRAY)

page_break()
doc.add_heading('1. Executive Summary',level=1)
doc.add_paragraph('SafetyOrbit mein case intake, workflow, medical review, duplicate assessment, follow-up, submissions, E2B exchange, literature screening, reconciliation, aggregate reporting, signal management, dashboards, audit integrity aur electronic approvals ka working foundation available hai. Agla objective in modules ko enterprise-grade depth, global regulatory intelligence aur production automation dena hai.')
callout('Recommended decision','Saare modules ek saath single release mein deploy na kiye jayen. Ek integrated target architecture banakar implementation ko ten controlled phases mein deliver kiya jaye. Har phase database migration, UI, permissions, audit trail, validation, automated tests aur operational documentation ke saath complete hoga.',GREEN)
doc.add_heading('Business outcome',level=2)
for x in ['Manual data entry aur repetitive checks mein reduction','Submission timelines aur compliance obligations ki real-time visibility','Consistent medical and regulatory decisions','Inspection-ready traceability, approvals and audit evidence','Sponsors, CRO teams, affiliates aur partners ke liye scalable operating model','Case intake se signal and aggregate reporting tak single source of truth']:
    add_bullet(x)
doc.add_heading('Target position',level=2)
doc.add_paragraph('Roadmap complete hone ke baad SafetyOrbit ek configurable end-to-end PV platform hoga jo small and mid-size pharma, biotech, CRO aur growing global safety operations ko support kar sakega. Licensed dictionaries, authority credentials aur formal organizational validation external dependencies rahenge.')

doc.add_heading('2. Current Foundation',level=1)
table(['Capability area','Current baseline','Roadmap direction'],[
('Case management','Structured case entry, workflow, assignment, follow-up and closure','Global case model, special situations, deeper medical assessment'),
('Regulatory reporting','Readiness checks, tracking and basic E2B(R3)','Authority profiles, gateway transport, scheduling and ACK lifecycle'),
('Safety surveillance','PRR/ROR screening and signal workflow','External datasets, advanced statistics, case series and risk actions'),
('Aggregate reports','Case snapshot and line listing','PBRER/PSUR/DSUR authoring, data lock and publishing'),
('Compliance','RBAC, audit hash, e-signature, four-eyes controls','Validation artifacts, retention, access review and operational controls'),
('Integrations','Basic XML/file exchange','REST APIs, email intake, EDC/RIM/QMS and partner adapters')],[1.35,2.35,2.8])

page_break()
doc.add_heading('3. Implementation Principles',level=1)
for t in [
('Configuration before customization','Country rules, workflows, destinations and templates configuration-driven honge.'),
('Compliance by design','Har material change audit, reason, user, timestamp aur approval context ke saath record hoga.'),
('Human-in-the-loop automation','AI/OCR suggestions final clinical decision nahi lenge; trained user verification mandatory hogi.'),
('Versioned regulatory knowledge','Rules, dictionaries, product labels and templates effective dates ke saath preserve honge.'),
('Secure integration','Credentials encrypted rahenge; inbound content validate aur quarantine hoga; retries observable honge.'),
('Incremental validation','Har phase ke requirements, tests and evidence package deliverable ka part honge.')]:
    doc.add_heading(t[0],level=2); doc.add_paragraph(t[1])

doc.add_heading('4. Target Architecture',level=1)
table(['Layer','Planned components','Why it matters'],[
('Experience','Role dashboards, worklists, case workspace, review queues','Users ko task-specific, controlled experience milega.'),
('Domain services','Cases, rules, submissions, signals, periodics, quality','Business logic consistent aur independently testable rahega.'),
('Integration','E2B gateway, REST API, email/document intake, partner adapters','External sources aur authorities ke saath reliable exchange.'),
('Data and knowledge','Safety DB, dictionaries, labels, rules, immutable audit','Single authoritative and historically traceable record.'),
('Platform controls','RBAC, e-signature, jobs, monitoring, retention, backup','Secure, supportable and inspection-ready operation.')],[1.2,2.6,2.7])

page_break()
doc.add_heading('5. Phase 1 - Global Regulatory Rules Engine',level=1)
callout('Objective','Har case ke liye applicable authority, report type, due date aur destination automatically determine karna.')
doc.add_heading('Kya implement hoga',level=2)
for x in ['Country/authority/product/license/case-type rule hierarchy','Initial, follow-up, amendment, nullification and downgrade rules','Seriousness, expectedness and study/post-market conditions','Working-day and country holiday calendars','Effective-dated rule versions and controlled activation','Automatic scheduling, recalculation, overrides and late-report reasons','Rule simulation screen: input case facts and preview obligations']:
    add_bullet(x)
doc.add_heading('Kaise implement hoga',level=2)
add_num('Normalized regulatory configuration tables and rule-expression model banega.')
add_num('Deterministic rules evaluator case facts ko active rule version ke against process karega.')
add_num('Rule result snapshot case/submission par store hoga so future rule changes historical decisions ko alter na karein.')
add_num('Admin configuration maker-checker approval aur regression test suite ke through publish hogi.')
doc.add_heading('Software use karne ka fayda',level=2)
for x in ['Manual deadline calculation kam hogi','Missed/late submissions ka risk reduce hoga','Same facts par repeatable regulatory decision milega','Audit ke samay rule version aur decision basis immediately available hoga']:
    add_bullet(x)
table(['Primary deliverables','Acceptance indicator'],[
('Rules configuration and simulator','Configured scenarios expected obligations return karein'),('Automated case scheduling','Case qualification par submissions auto-create hon'),('Rule audit/versioning','Published rule edit na ho; new version required ho')],[3.7,2.8])

page_break()
doc.add_heading('6. Phase 2 - Medical Assessment and Listedness',level=1)
callout('Objective','Case ki clinical evaluation ko structured, consistent aur reviewable banana.')
doc.add_heading('Kya implement hoga',level=2)
for x in ['Event-level seriousness and seriousness criteria','Reporter and company causality; WHO-UMC/Naranjo support','Dechallenge, rechallenge and alternative causes','Expectedness/listedness against RSI, CCDS, SmPC and USPI versions','AESI, IME/DME, medication error and special-situation classification','Pregnancy, lactation, overdose, misuse, abuse and exposure workflows','Medical narrative review and independent sign-off']:
    add_bullet(x)
doc.add_heading('Kaise implement hoga',level=2)
doc.add_paragraph('Assessment ko case-event-product-license level par model kiya jayega. Product label documents structured listed terms aur effective dates carry karenge. Assessment changes reason-for-change aur full audit ke saath versioned rahenge. Workflow processor, medical reviewer aur approver ki responsibilities segregate karega.')
doc.add_heading('Fayda',level=2)
for x in ['Clinical decisions standardized honge','Expectedness-driven submissions accurate hongi','Reviewer rework aur free-text ambiguity reduce hogi','Aggregate reports aur signals ko higher-quality structured data milega']:
    add_bullet(x)

doc.add_heading('7. Phase 3 - Production E2B Gateway',level=1)
callout('Objective','Authority aur partner electronic exchange ko secure, validated and observable banana.')
table(['Scope','Implementation approach','Benefit'],[
('E2B(R2/R3)','Versioned XSD/Schematron profiles and mapping','Invalid messages transmission se pehle block'),
('Transport adapters','HTTPS, AS2 and SFTP abstraction','Authority-specific connectivity without core rewrite'),
('ACK lifecycle','ACK1/2/3 correlation, timeout and retry state machine','Delivery status clearly traceable'),
('Security','Certificate vault, rotation alerts, encrypted secrets','Credential exposure risk lower'),
('Operations','Queues, retry policy, dead-letter and reconciliation','Failed transmissions quickly recoverable')],[1.25,2.75,2.5])
callout('External dependency','Production activation ke liye authority/partner credentials, endpoint certification aur organization-owned certificates required honge.',GOLD)

page_break()
doc.add_heading('8. Phase 4 - Dictionary Lifecycle Management',level=1)
doc.add_heading('Kya implement hoga',level=2)
for x in ['MedDRA hierarchy browser and versioned coding','WHODrug product coding','EDQM routes and dose forms','Auto-code suggestions with confidence and manual verification','Dictionary upgrade, impact analysis and controlled recoding','Company product dictionary, aliases and license mapping','Historical preservation of original and coded terms']:
    add_bullet(x)
doc.add_heading('Kaise aur fayda',level=2)
doc.add_paragraph('Dictionary packages controlled import job se staging area mein load honge, validation ke baad maker-checker activation hogi. Cases dictionary version retain karenge. Isse consistent coding, faster entry, regulatory compatibility aur upgrade traceability milegi.')
callout('Licensing note','Application framework implement ho sakta hai, lekin official MedDRA/WHODrug content organization ko valid license ke through provide karna hoga.',GOLD)

doc.add_heading('9. Phase 5 - Aggregate Report Authoring',level=1)
doc.add_heading('Kya implement hoga',level=2)
for x in ['PBRER/PSUR and DSUR project lifecycle','Data-lock point and frozen dataset','Interval and cumulative line listings/tabulations','Exposure denominator and incidence calculations','Collaborative section authoring, comments and assignments','Benefit-risk, signals, literature and safety actions integration','Review/approval workflow and controlled Word/PDF publishing','Submission calendar and dossier version history']:
    add_bullet(x)
doc.add_heading('Fayda',level=2)
doc.add_paragraph('Spreadsheet-driven compilation kam hogi, report data reproducible rahega, cross-functional review visible hogi aur final report ke source cases/signals/literature tak traceability available hogi.')

page_break()
doc.add_heading('10. Phase 6 - Multi-channel and AI-assisted Intake',level=1)
table(['Input channel','Processing','Controlled outcome'],[
('Email/API/Web portal','Source capture, malware/type validation, metadata','New intake work item'),
('PDF/scan/image','OCR and document classification','Extracted candidate fields'),
('Word/Excel/XML','Structured parsing and mapping','Pre-populated intake record'),
('Audio/call center','Transcription and entity extraction','Human-review transcription'),
('Any channel','Duplicate/follow-up classification','Merge/new-case recommendation')],[1.35,2.55,2.6])
doc.add_heading('Control model',level=2)
for x in ['AI output confidence score ke saath suggestion hoga','User acceptance/rejection learning evidence ke liye logged hogi','Protected health information approved providers/environment tak limited hogi','Low-confidence or contradictory values mandatory manual review mein jayenge']:
    add_bullet(x)
doc.add_heading('Fayda',level=2)
doc.add_paragraph('Intake turnaround time aur repetitive transcription reduce hogi, source documents centralized rahenge aur case processors verification and medical quality par focus kar sakenge.')

doc.add_heading('11. Phase 7 - Advanced Signal and Risk Management',level=1)
for x in ['PRR/ROR ke saath EBGM/MGPS and information component framework','Age, sex, region, indication and time-period stratification','External and internal dataset connectors','Case-series review, time-to-onset and trend visualization','Signal meetings, validation, prioritization and assessment workflow','Risk actions, owners, due dates, RMP/REMS linkage','Automatically generated signal summary report']:
    add_bullet(x)
callout('Value','Earlier risk detection, lower statistical noise, complete decision traceability aur benefit-risk governance ko single workspace mein lana.',GREEN)

page_break()
doc.add_heading('12. Phase 8 - Affiliate and Partner Exchange',level=1)
table(['Planned capability','How it works','Operational benefit'],[
('Safety agreements','Partner obligations, timelines and products configured','Contractual responsibilities visible'),
('Case distribution','Rules-based outbound package and recipient masking','Correct data correct partner ko'),
('Local/global versions','Affiliate assessment and central consolidation','Local compliance with global oversight'),
('Exchange reconciliation','Expected vs received/sent items automatically matched','Missing exchange quickly identified'),
('Partner portal/API','Secure submission, queries and status','Email dependency and duplicate entry reduced')],[1.45,2.6,2.45])

doc.add_heading('13. Phase 9 - Quality, Deviations and CAPA',level=1)
for x in ['Risk-based and random QC sampling','Configurable QC checklists and defect taxonomy','Correction/rework workflow with response SLA','Deviation and root-cause analysis','CAPA actions, effectiveness checks and closure approval','Training/qualification gate before regulated tasks','Error trends by process, team, source and product']:
    add_bullet(x)
doc.add_paragraph('Is module se quality review sirf case checkbox nahi rahega; defects, causes, corrective actions aur effectiveness end-to-end traceable honge.')

doc.add_heading('14. Phase 10 - Enterprise Platform and Validation',level=1)
for x in ['REST APIs, webhooks and integration monitoring','SAML/OIDC SSO, MFA hooks and SCIM provisioning','Fine-grained field and sponsor-level data access','Background-job dashboard, metrics, alerts and dead-letter management','Backup/restore, retention, archival and legal hold controls','Requirements traceability, IQ/OQ/PQ templates and validation evidence','Periodic access review and audit-trail review workflows','Performance, security, disaster-recovery and penetration-test readiness']:
    add_bullet(x)
callout('Value','Platform scale, supportability, security posture aur inspection readiness improve hogi. Formal validation execution organization ke approved quality system ke under complete hogi.',GREEN)

page_break()
doc.add_heading('15. Recommended Delivery Sequence',level=1)
table(['Wave','Phases','Why this order','Exit condition'],[
('Foundation','1 Regulatory rules; 2 Medical assessment','Submissions and reports ko trusted decisions/data chahiye','Rules and assessments validated on approved scenarios'),
('Compliance exchange','3 E2B gateway; 4 Dictionaries','Standardized coded data and transport backbone','Certified test messages and controlled dictionary activation'),
('Safety intelligence','5 Periodics; 6 Intake; 7 Signals','Automation and analytics foundation data consume karte hain','Frozen reports, verified intake and traceable signals'),
('Operating model','8 Partners; 9 Quality','Cross-organization scale and continuous quality','Reconciliation and CAPA workflows operational'),
('Enterprise hardening','10 Platform/validation','Production scale and inspection evidence','Security, DR, performance and validation gates passed')],[.85,1.75,2.25,1.65],font_size=8.7)

doc.add_heading('Phase definition of done',level=2)
for x in ['Approved functional and compliance requirements','Database migration with rollback approach','Role-based UI and access-control checks','Audit trail and electronic-signature coverage','Automated unit/integration/regression tests','Security and negative-path testing','Operational monitoring and support runbook','User guide, release notes and validation evidence','Product owner and quality acceptance']:
    add_bullet(x)

doc.add_heading('16. Expected Benefits by Stakeholder',level=1)
table(['Stakeholder','Key benefits'],[
('Case processor','Less re-entry, guided workflow, automatic deadlines and coding support'),
('Medical reviewer','Structured assessments, listedness context and focused review queues'),
('PV manager','Workload, compliance, quality and signal oversight in real time'),
('Regulatory team','Authority-specific schedules, validated output and transmission status'),
('Quality/QA','Immutable evidence, segregation of duties, deviations and CAPA traceability'),
('Sponsor/CRO leadership','Scalable operations, measurable productivity and reduced compliance risk'),
('IT/support','Observable integrations, controlled configuration and maintainable services')],[1.55,4.95])

page_break()
doc.add_heading('17. Success Measures',level=1)
table(['KPI','What improvement should be measured'],[
('Intake cycle time','Source receipt to valid case creation'),('Touch time per case','Manual processing minutes by case type'),
('Right-first-time rate','Cases passing QC without material rework'),('Submission compliance','On-time submissions by authority and report type'),
('Coding productivity','Auto-suggestion acceptance and recoding rates'),('Gateway reliability','Successful first-pass delivery and ACK turnaround'),
('Periodic efficiency','Data lock to approved report duration'),('Signal efficiency','Detection to validation/decision duration'),
('Quality trend','Critical/major/minor defects and CAPA recurrence'),('System reliability','Availability, job failures and recovery time')],[2.0,4.5])

doc.add_heading('18. Dependencies and Constraints',level=1)
for x in ['Licensed MedDRA, WHODrug and other controlled terminology packages','FDA/EMA/MHRA/PMDA or partner test and production credentials','Approved company product labels, licenses and reporting rules','Privacy-approved OCR/AI providers or on-premise models','Safety agreements and affiliate responsibilities','Quality-approved SOPs, validation plan and acceptance criteria','Representative anonymized test cases and regulatory message samples','Infrastructure decisions for hosting, secrets, monitoring and disaster recovery']:
    add_bullet(x)
callout('Important','Software implementation regulatory certification ka substitute nahi hai. Production GxP use ke liye organization-specific validation, SOP alignment, training, access governance aur ongoing change control required hoga.',RED)

doc.add_heading('19. Immediate Next Step',level=1)
doc.add_paragraph('Implementation start karne se pehle Phase 1 aur Phase 2 ka detailed Product Requirements Document (PRD), data model, permission matrix, rule examples aur acceptance-test catalogue approve kiya jaye. Ye foundation remaining gateway, submissions, aggregate reporting aur signal modules ko rework se bachayegi.')
add_num('Current database and workflows ka baseline freeze karein.')
add_num('Target countries, authorities, products and case types prioritize karein.')
add_num('Regulatory rule catalogue and medical-assessment fields approve karein.')
add_num('Phase 1-2 schema, screens, services, migrations and tests implement karein.')
add_num('Pilot users ke saath UAT aur quality review complete karein.')
add_num('Controlled release ke baad next wave activate karein.')
callout('Recommended first implementation','Global Regulatory Rules Engine + Structured Medical Assessment and Listedness.',GREEN)

doc.core_properties.title='SafetyOrbit Enterprise Pharmacovigilance Implementation Roadmap'
doc.core_properties.subject='Implementation scope, approach, benefits, phases and dependencies'
doc.core_properties.author='SafetyOrbit Product Team'
doc.core_properties.keywords='SafetyOrbit, pharmacovigilance, roadmap, E2B, signal management, aggregate reporting'
doc.save(OUT)
print(OUT.resolve())
