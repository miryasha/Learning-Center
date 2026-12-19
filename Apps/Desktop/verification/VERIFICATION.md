# Verification report

Made by `skills/tools/verify.ps1` on 2026-12-19 10:17 in 3.2 minutes.

**Result: everything works.** Every check passed.

| # | Check | Result | Details | Time | Full output |
|---|---|---|---|---|---|
| 1 | Node.js 22 or newer | **PASS** | v22.20.0 |  |  |
| 2 | .NET 10 SDK | **PASS** | 10.0.405 (%USERPROFILE%\AppData\Local\Microsoft\dotnet\dotnet.exe) |  |  |
| 3 | Edge or Chrome | **PASS** | msedge.exe |  |  |
| 4 | SQL Server LocalDB (for ClinicSuite) | **PASS** | Microsoft SQL Server 2019 (15.0.4382.1) |  |  |
| 5 | Course: build the pages | **PASS** | Built 17 modules (17 written), 26 decisions, start page index.html. No problems. | 0.2 s | [logs/01-course-build.txt](logs/01-course-build.txt) |
| 6 | Course: known mistakes have not come back | **PASS** | 7 rules, 0 matches | 0.1 s | [logs/02-course-rules.txt](logs/02-course-rules.txt) |
| 7 | Course: every page works in a browser | **PASS** | 18 pages checked, 0 with problems. | 75.6 s | [logs/03-course-pages.txt](logs/03-course-pages.txt) |
| 8 | TimeLog: build with zero warnings | **PASS** | 0 warnings, 0 errors | 6.5 s | [logs/04-timelog-build.txt](logs/04-timelog-build.txt) |
| 9 | TimeLog: code format | **PASS** | no changes needed | 9.3 s | [logs/05-timelog-format.txt](logs/05-timelog-format.txt) |
| 10 | TimeLog: unit, integration and architecture tests | **PASS** | 86 of 86 passed | 4 s | [logs/06-timelog-tests.txt](logs/06-timelog-tests.txt) |
| 11 | TimeLog: the real app, used end to end | **PASS** | 3 of 3 passed | 17.1 s | [logs/07-timelog-ui-tests.txt](logs/07-timelog-ui-tests.txt) |
| 12 | InventoryDesk: build with zero warnings | **PASS** | 0 warnings, 0 errors | 4 s | [logs/08-inventorydesk-build.txt](logs/08-inventorydesk-build.txt) |
| 13 | InventoryDesk: code format | **PASS** | no changes needed | 8.5 s | [logs/09-inventorydesk-format.txt](logs/09-inventorydesk-format.txt) |
| 14 | InventoryDesk: unit, integration and architecture tests | **PASS** | 109 of 109 passed | 4.4 s | [logs/10-inventorydesk-tests.txt](logs/10-inventorydesk-tests.txt) |
| 15 | InventoryDesk: the real app, used end to end | **PASS** | 3 of 3 passed | 15.8 s | [logs/11-inventorydesk-ui-tests.txt](logs/11-inventorydesk-ui-tests.txt) |
| 16 | ClinicSuite: build with zero warnings | **PASS** | 0 warnings, 0 errors | 6.5 s | [logs/12-clinicsuite-build.txt](logs/12-clinicsuite-build.txt) |
| 17 | ClinicSuite: code format | **PASS** | no changes needed | 13.9 s | [logs/13-clinicsuite-format.txt](logs/13-clinicsuite-format.txt) |
| 18 | ClinicSuite: unit, integration and architecture tests | **PASS** | 128 of 128 passed | 7.2 s | [logs/14-clinicsuite-tests.txt](logs/14-clinicsuite-tests.txt) |
| 19 | ClinicSuite: the real app, used end to end | **PASS** | 2 of 2 passed | 19.5 s | [logs/15-clinicsuite-ui-tests.txt](logs/15-clinicsuite-ui-tests.txt) |

## The apps as the UI tests saw them

### TimeLog

**projects**

![projects](screenshots/TimeLog/01-projects.png)

**timer running**

![timer running](screenshots/TimeLog/02-timer-running.png)

**overlap refused**

![overlap refused](screenshots/TimeLog/03-overlap-refused.png)

**weekly report**

![weekly report](screenshots/TimeLog/04-weekly-report.png)

**dark theme**

![dark theme](screenshots/TimeLog/05-dark-theme.png)

**after restart**

![after restart](screenshots/TimeLog/06-after-restart.png)


### InventoryDesk

**new product**

![new product](screenshots/InventoryDesk/01-new-product.png)

**rule broken**

![rule broken](screenshots/InventoryDesk/02-rule-broken.png)

**list with low stock**

![list with low stock](screenshots/InventoryDesk/03-list-with-low-stock.png)

**issue refused**

![issue refused](screenshots/InventoryDesk/04-issue-refused.png)

**stock received**

![stock received](screenshots/InventoryDesk/05-stock-received.png)

**backed up**

![backed up](screenshots/InventoryDesk/06-backed-up.png)

**import result**

![import result](screenshots/InventoryDesk/07-import-result.png)

**restore choose**

![restore choose](screenshots/InventoryDesk/08-restore-choose.png)

**restored**

![restored](screenshots/InventoryDesk/09-restored.png)


### ClinicSuite

**register patient**

![register patient](screenshots/ClinicSuite/01-register-patient.png)

**duplicate refused**

![duplicate refused](screenshots/ClinicSuite/02-duplicate-refused.png)

**patient chart**

![patient chart](screenshots/ClinicSuite/03-patient-chart.png)

**booking**

![booking](screenshots/ClinicSuite/04-booking.png)

**double booking refused**

![double booking refused](screenshots/ClinicSuite/05-double-booking-refused.png)

**calendar**

![calendar](screenshots/ClinicSuite/06-calendar.png)

**invoice created**

![invoice created](screenshots/ClinicSuite/07-invoice-created.png)

**payment recorded**

![payment recorded](screenshots/ClinicSuite/08-payment-recorded.png)

**server down**

![server down](screenshots/ClinicSuite/09-server-down.png)


## This computer

- Windows: Microsoft Windows NT 10.0.26300.0
- PowerShell: 5.1.26100.10248
- Node.js: v22.20.0
- .NET SDK: 10.0.405 (%USERPROFILE%\AppData\Local\Microsoft\dotnet\dotnet.exe)
- Browser: msedge.exe
- SQL Server for ClinicSuite: Microsoft SQL Server 2019 (15.0.4382.1)
