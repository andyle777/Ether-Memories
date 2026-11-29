$ErrorActionPreference='Stop'
$cases=@(
 @('A01','normal completion','PhaseA.UnifiedAggregate.Tests.ps1'),
 @('A02','startup timeout',''),
 @('A03','operation timeout','PhaseA.UnifiedAggregate.Tests.ps1'),
 @('A04','aggregate timeout between attempts','PhaseA.AggregateInjected.Tests.ps1'),
 @('A05','aggregate timeout during attempt','PhaseA.AggregateInjected.Tests.ps1'),
 @('A06','deadline equality','PhaseA.PublicationBoundary.Tests.ps1'),
 @('A07','late response','PhaseA.UnifiedAggregate.Tests.ps1'),
 @('A08','blocked process transport',''),
 @('A09','failed ownership binding','PhaseA.OwnedReservation.Tests.ps1'),
 @('A10','late synthetic ownership','PhaseA.SyntheticOwnership.Tests.ps1'),
 @('A11','synthetic active descendant','PhaseA.AggregateAccounting.Tests.ps1'),
 @('A12','unconfirmed termination','PhaseA.AggregateInjected.Tests.ps1'),
 @('A13','incomplete job observations','PhaseA.AggregateAccounting.Tests.ps1'),
 @('A14','missing notification','PhaseA.AggregateAccounting.Tests.ps1'),
 @('A15','pending synthetic I/O','PhaseA.OwnedPendingIo.Tests.ps1'),
 @('A16','unconfirmed cancellation','PhaseA.ReadDiagnosticFaults.Tests.ps1'),
 @('A17','cleanup failure','PhaseA.AggregateAccounting.Tests.ps1'),
 @('A18','cleanup budget expiry',''),
 @('A19','repeated synthetic release','PhaseA.SyntheticOwnership.Tests.ps1'),
 @('A20','retry during unresolved ownership','PhaseA.UnifiedAggregate.Tests.ps1'),
 @('A21','partial native initialization',''),
 @('A22','late worker exception','PhaseA.IndependentControl.Tests.ps1'),
 @('A23','unrecognized or substituted worker','PhaseA.AggregateAdapterTamper.Tests.ps1'),
 @('A24','deadline and admission','PhaseA.StateOnlyAdmission.Tests.ps1'),
 @('A25','native gate fail closed','PhaseA.AggregateAdapterTamper.Tests.ps1')
)
$results=@{}
foreach($suite in @($cases | ForEach-Object {$_[2]} | Where-Object {$_} | Select-Object -Unique)) {
 & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot $suite)
 $results[$suite]=$LASTEXITCODE
 "SUITE_EXIT $suite $LASTEXITCODE"
}
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'PhaseA.ReadDeadline.Tests.ps1')
$deadlineExit=$LASTEXITCODE
"SUITE_EXIT PhaseA.ReadDeadline.Tests.ps1 $deadlineExit"
if($deadlineExit -ne 0){$results['PhaseA.StateOnlyAdmission.Tests.ps1']=$deadlineExit}
foreach($case in $cases){if(-not $case[2]){"$($case[0]) NOT_RUN $($case[1])"}else{"$($case[0]) SYNTHETIC_EXECUTED exit=$($results[$case[2]]) $($case[1])"}}
if(@($results.Values | Where-Object {$_ -ne 0}).Count -gt 0){exit 1}
