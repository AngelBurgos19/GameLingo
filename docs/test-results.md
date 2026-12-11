

\# GameLingo — Test Execution Report



\## 1. Document Information



| Property | Value |

|---|---|

| Project | GameLingo |

| Author | Angel Burgos |

| Version | 1.0 |

| Related Document | \[Software Test Plan](test-plan.md) |



\## 2. Execution Summary



\### Test Run: TR-001



| Property | Value |

|---|---|

| Date | 2026-12-11 |

| Component | RecognitionQualityService |

| Test Type | Automated Unit Testing |

| Framework | xUnit |

| Runtime | .NET 10.0.16 |

| Platform | Windows x64 |

| Git Commit | Pending registration |

| Build Status | Successful |

| Build Duration | 3.2 seconds |

| Test Duration | 1.9 seconds |



\## 3. Test Results



| Metric | Result |

|---|---:|

| Total Tests | 24 |

| Passed | 24 |

| Failed | 0 |

| Skipped | 0 |

| Pass Rate | 100% |



\### Results by Category



| Category | Total | Passed | Failed |

|---|---:|---:|---:|

| Boundary Value Testing | 14 | 14 | 0 |

| Empty Input Testing | 4 | 4 | 0 |

| Non-Finite Input Testing | 6 | 6 | 0 |

| Total | 24 | 24 | 0 |



\## 4. Boundary Value Test Results



| Test ID | Average | Minimum | Expected | Status |

|---|---:|---:|---|---|

| TC-QUA-001 | 0.7499 | 0.70 | Rejected | Passed |

| TC-QUA-002 | 0.7500 | 0.40 | Temporary | Passed |

| TC-QUA-003 | 0.7501 | 0.40 | Temporary | Passed |

| TC-QUA-004 | 0.85 | 0.3999 | Rejected | Passed |

| TC-QUA-005 | 0.85 | 0.4000 | Temporary | Passed |

| TC-QUA-006 | 0.85 | 0.4001 | Temporary | Passed |

| TC-QUA-007 | 0.8999 | 0.70 | Temporary | Passed |

| TC-QUA-008 | 0.9000 | 0.70 | Persistent | Passed |

| TC-QUA-009 | 0.9001 | 0.70 | Persistent | Passed |

| TC-QUA-010 | 0.95 | 0.6999 | Temporary | Passed |

| TC-QUA-011 | 0.95 | 0.7000 | Persistent | Passed |

| TC-QUA-012 | 0.95 | 0.7001 | Persistent | Passed |

| TC-QUA-013 | 0.00 | 0.00 | Rejected | Passed |

| TC-QUA-014 | 1.00 | 1.00 | Persistent | Passed |



\## 5. Empty Input Test Results



| Input | Expected | Status |

|---|---|---|

| Empty string | Rejected | Passed |

| Whitespace | Rejected | Passed |

| Tab | Rejected | Passed |

| Newline | Rejected | Passed |



\## 6. Non-Finite Input Test Results



| Input | Expected | Status |

|---|---|---|

| NaN average confidence | Rejected | Passed |

| NaN minimum confidence | Rejected | Passed |

| Positive infinity average | Rejected | Passed |

| Positive infinity minimum | Rejected | Passed |

| Negative infinity average | Rejected | Passed |

| Negative infinity minimum | Rejected | Passed |



\## 7. Execution Evidence



Command:



&#x20;   dotnet test GameLingo.Tests/GameLingo.Tests.csproj



Observed output:



&#x20;   Test summary: total: 24, failed: 0,

&#x20;   succeeded: 24, skipped: 0, duration: 1.9s

&#x20;   Build succeeded in 3.2s



\## 8. Technical Findings



\### FIND-001 — Confidence Range Validation



Status: Under Review



The current quality validation service rejects

non-finite confidence values but does not explicitly

validate the upper confidence limit of 1.0.



Additional robustness tests are required to determine

whether validation should be enforced by this service

or by the component producing recognition results.



\### FIND-002 — OpenCV Loop Optimization



Status: Open



An earlier build reported warning OCVS002 in

VerticalTextPreprocessor.cs.



Repeated access to Mat.Rows inside a loop may

introduce unnecessary native interop overhead.



Proposed improvement:



Cache the row count before entering the loop.



The performance impact has not yet been measured.



\## 9. Conclusion



All 24 automated unit tests for

RecognitionQualityService passed successfully.



The results validate the tested confidence thresholds,

empty input handling, and non-finite input rejection.



No failures were observed in this test execution.



These results do not establish complete application

correctness or overall code coverage.



\## 10. Next Testing Activities



\- TranslationCacheService unit testing.

\- TextGroupService unit testing.

\- CTCDecoder unit testing.

\- RecognitionSelector unit testing.

\- SQLite integration testing.

\- Code coverage measurement.

\- Continuous integration with GitHub Actions.



\## 11. Revision History



| Version | Description |

|---|---|

| 1.0 | Initial automated test execution report |



