

\# GameLingo — Software Test Plan



\## 1. Document Information



| Property | Value |

|---|---|

| Project | GameLingo |

| Author | Angel Burgos |

| Version | 1.0 |

| Status | Planned |

| Related Documents | \[Architecture](architecture.md), \[Technical Design](technical-design.md) |



\## 2. Purpose



This document defines the testing strategy, test scope,

test cases, acceptance criteria, and defect management

process for GameLingo.



The objective is to verify software functionality,

reliability, performance, and maintainability while

reducing the risk of regression during development.



\## 3. Testing Objectives



\- Verify correct text detection and recognition.

\- Validate horizontal and vertical Japanese OCR.

\- Verify multi-column dialogue grouping.

\- Validate OCR confidence classification.

\- Verify translation cache behavior.

\- Evaluate application performance.

\- Validate error handling and cancellation.

\- Prevent regressions in existing functionality.

\- Establish a foundation for automated testing.



\## 4. Test Scope



\### 4.1 In Scope



\- Mouse tracking.

\- Screen capture.

\- Adaptive capture.

\- Text detection.

\- Text region selection.

\- Text grouping.

\- Horizontal OCR.

\- Vertical OCR.

\- CTC decoding.

\- Recognition candidate selection.

\- Recognition quality validation.

\- In-memory translation cache.

\- SQLite translation cache.

\- DeepL integration.

\- User interface behavior.

\- Performance and resource consumption.



\### 4.2 Out of Scope



\- Offline translation.

\- Non-Windows operating systems.

\- Automatic speech bubble detection.

\- Installer and deployment validation.

\- Comprehensive multilingual OCR accuracy.



These features are excluded from the current

testing scope because they are not implemented

or are not currently supported.



\## 5. Testing Strategy



| Test Type | Objective | Tools |

|---|---|---|

| Unit Testing | Validate individual components | xUnit (planned) |

| Integration Testing | Validate component interactions | xUnit, SQLite (planned) |

| Functional Testing | Validate application behavior | Manual testing |

| Regression Testing | Detect broken functionality | xUnit, manual testing |

| Performance Testing | Measure execution time | Stopwatch, application logs |

| Boundary Testing | Validate threshold and capacity limits | xUnit (planned) |

| Negative Testing | Validate invalid inputs and failures | xUnit, manual testing |

| UI Testing | Validate overlay and controls | Manual testing |



\## 6. Test Environment



| Property | Configuration |

|---|---|

| Operating System | Windows |

| Runtime | .NET 10 |

| Development Environment | Visual Studio |

| Application Framework | WPF |

| OCR Engine | ONNX Runtime |

| Image Processing | OpenCvSharp |

| Database | SQLite |

| Translation Provider | DeepL API |

| Automated Test Framework | xUnit (planned) |

| Version Control | Git |



Hardware specifications, operating system version,

model versions, and tested commit hashes must be

recorded in the corresponding test execution report.



\## 7. Test Case Identification



Test cases follow this naming convention:



&#x20;   TC-\[MODULE]-\[NUMBER]



Examples:



\- TC-OCR-001

\- TC-CACHE-001

\- TC-UI-001



\### Module Identifiers



| Identifier | Module |

|---|---|

| CAP | Screen Capture |

| DET | Text Detection |

| GRP | Text Grouping |

| OCR | Text Recognition |

| CTC | CTC Decoder |

| SEL | Recognition Selector |

| QUA | Quality Validation |

| CACHE | Translation Cache |

| API | Translation API |

| UI | User Interface |

| PERF | Performance |

| SEC | Security |



\## 8. Test Priority



| Priority | Description |

|---|---|

| P0 | Critical functionality or data integrity |

| P1 | Important application functionality |

| P2 | Secondary functionality or usability |

| P3 | Minor improvements and cosmetic behavior |



\## 9. Functional Test Cases



\### 9.1 Screen Capture



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-CAP-001 | Keep cursor stationary | Capture begins after the configured idle threshold | P1 |

| TC-CAP-002 | Move cursor continuously | OCR does not repeatedly execute during movement | P1 |

| TC-CAP-003 | Capture near screen boundary | Capture remains within monitor bounds | P0 |

| TC-CAP-004 | Detect truncated text | Adaptive capture attempts expansion | P1 |

| TC-CAP-005 | Reach expansion limit | Processing stops expanding at the configured limit | P1 |

| TC-CAP-006 | Place cursor over GameLingo window | Application avoids capturing its own interface | P1 |



\### 9.2 Text Detection



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-DET-001 | Image containing horizontal text | Text regions are detected | P1 |

| TC-DET-002 | Image containing vertical text | Vertical text regions are detected | P1 |

| TC-DET-003 | Image without text | No valid text region is selected | P1 |

| TC-DET-004 | Multiple text regions | Region nearest to the cursor is selected | P1 |

| TC-DET-005 | Equidistant text regions | Smaller region is preferred | P2 |



\### 9.3 Text Grouping



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-GRP-001 | Two compatible vertical columns | Both columns form one group | P1 |

| TC-GRP-002 | Three compatible vertical columns | All compatible columns are grouped | P1 |

| TC-GRP-003 | Widely separated dialogues | Unrelated columns remain separate | P0 |

| TC-GRP-004 | Vertical columns in random input order | Output is sorted from right to left | P0 |

| TC-GRP-005 | Horizontal text region | Region is returned without vertical grouping | P1 |

| TC-GRP-006 | Potential furigana region | Incompatible small region is excluded | P2 |

| TC-GRP-007 | More than 12 compatible columns | Group does not exceed configured capacity | P1 |

| TC-GRP-008 | Abnormal column spacing | Incompatible neighboring column is excluded | P1 |



\### 9.4 OCR Recognition



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-OCR-001 | Horizontal Japanese text | Recognized text matches reference transcription | P0 |

| TC-OCR-002 | Vertical Japanese text | Recognized text matches reference transcription | P0 |

| TC-OCR-003 | Multi-column dialogue | Text is combined in Japanese reading order | P0 |

| TC-OCR-004 | Reconstruction segmentation failure | Rotation fallback remains available | P1 |

| TC-OCR-005 | Empty recognition result | No translation request is generated | P0 |

| TC-OCR-006 | Long text line | Recognition completes without an unhandled exception | P1 |



\### 9.5 CTC Decoder



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-CTC-001 | Consecutive repeated tokens | Repeated tokens collapse into one character | P0 |

| TC-CTC-002 | Repeated tokens separated by blank | Both characters are preserved | P0 |

| TC-CTC-003 | Blank tokens only | Empty recognition result | P1 |

| TC-CTC-004 | Known character indices | Correct dictionary mapping | P0 |

| TC-CTC-005 | Invalid tensor dimensions | Invalid input is rejected | P1 |

| TC-CTC-006 | Known character probabilities | Confidence values match expected calculations | P1 |



\### 9.6 Recognition Selector



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-SEL-001 | Reconstruction has a sufficiently higher score | Reconstruction is selected | P1 |

| TC-SEL-002 | Rotation has a higher score | Rotation is selected | P1 |

| TC-SEL-003 | Reconstruction improvement below threshold | Rotation is retained | P1 |

| TC-SEL-004 | Empty rotation result | Valid reconstruction is selected | P1 |

| TC-SEL-005 | Empty reconstruction result | Valid rotation is selected | P1 |

| TC-SEL-006 | Incomplete high-confidence result | Coverage penalty affects candidate score | P1 |



\## 10. Boundary Value Testing



\### 10.1 Recognition Quality Validation



Current quality thresholds:



\- Minimum accepted average confidence: 0.75.

\- Minimum accepted character confidence: 0.40.

\- Persistent average confidence: 0.90.

\- Persistent minimum confidence: 0.70.



| ID | Average | Minimum | Expected Result |

|---|---:|---:|---|

| TC-QUA-001 | 0.7499 | 0.80 | Rejected |

| TC-QUA-002 | 0.7500 | 0.40 | Temporary |

| TC-QUA-003 | 0.7501 | 0.40 | Temporary |

| TC-QUA-004 | 0.85 | 0.3999 | Rejected |

| TC-QUA-005 | 0.85 | 0.4000 | Temporary |

| TC-QUA-006 | 0.85 | 0.4001 | Temporary |

| TC-QUA-007 | 0.8999 | 0.70 | Temporary |

| TC-QUA-008 | 0.9000 | 0.70 | Persistent |

| TC-QUA-009 | 0.9001 | 0.70 | Persistent |

| TC-QUA-010 | 0.95 | 0.6999 | Temporary |

| TC-QUA-011 | 0.95 | 0.7000 | Persistent |

| TC-QUA-012 | 0.95 | 0.7001 | Persistent |

| TC-QUA-013 | 0.00 | 0.00 | Rejected |

| TC-QUA-014 | 1.00 | 1.00 | Persistent |



TC-QUA-001 uses synthetic inputs to isolate

the average confidence threshold.



Invalid or inconsistent confidence inputs

require additional robustness testing.



\## 11. Translation Cache Testing



\### 11.1 In-Memory Cache



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-CACHE-001 | Retrieve existing translation | Cache hit returns correct translation | P0 |

| TC-CACHE-002 | Retrieve unknown translation | Cache miss | P1 |

| TC-CACHE-003 | Update existing translation | Latest translation is returned | P1 |

| TC-CACHE-004 | Exceed configured capacity | Least recently used entry is removed | P1 |

| TC-CACHE-005 | Same text with different target languages | Entries remain independent | P0 |

| TC-CACHE-006 | Access an existing entry | Entry becomes most recently used | P1 |

| TC-CACHE-007 | Clear cache | All entries are removed | P1 |

| TC-CACHE-008 | Concurrent access | No cache corruption or unhandled exception | P0 |



\### 11.2 Persistent Cache



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-CACHE-009 | Store and retrieve translation | Correct translation is returned | P0 |

| TC-CACHE-010 | Restart application | Persistent translation remains available | P0 |

| TC-CACHE-011 | Insert duplicate translation key | Existing entry is updated without duplication | P1 |

| TC-CACHE-012 | Exceed configured database capacity | Older entries are removed according to eviction policy | P1 |

| TC-CACHE-013 | Temporary OCR quality | No new persistent entry is created | P0 |

| TC-CACHE-014 | Rejected OCR quality | No translation or cache write occurs | P0 |

| TC-CACHE-015 | Persistent cache hit | Translation is promoted to RAM cache | P1 |



Automated database tests must use an isolated

test database rather than the production cache.



\## 12. API Integration Testing



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-API-001 | Valid translation request | Translated text is returned | P0 |

| TC-API-002 | Invalid API credentials | Failure is handled without crashing | P0 |

| TC-API-003 | Network unavailable | Failure is handled gracefully | P0 |

| TC-API-004 | Request timeout | Application handles the timeout | P1 |

| TC-API-005 | Cursor moves during translation | Stale translation is not displayed | P0 |

| TC-API-006 | Translation available in cache | No external API request is required | P0 |



Mock HTTP responses should be used for automated

integration tests whenever possible.



Live API tests must be executed separately

to avoid unnecessary API consumption.



\## 13. User Interface Testing



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-UI-001 | Start application | Compact interface is displayed | P1 |

| TC-UI-002 | Press Start | OCR processing becomes active | P0 |

| TC-UI-003 | Press Stop | New OCR processing stops | P0 |

| TC-UI-004 | Switch to development mode | Debug information becomes visible | P1 |

| TC-UI-005 | Return to compact mode | Debug information is hidden | P1 |

| TC-UI-006 | Resize window | Interface remains usable | P2 |

| TC-UI-007 | Drag window | Window position changes correctly | P2 |

| TC-UI-008 | Close during processing | Application releases resources and exits | P0 |



\## 14. Performance Testing



\### Metrics



The following metrics will be collected:



\- Screen capture execution time.

\- Text detection execution time.

\- Text grouping execution time.

\- OCR inference time.

\- CTC decoding time.

\- RAM cache lookup time.

\- SQLite cache lookup time.

\- DeepL API response time.

\- End-to-end processing latency.

\- CPU usage.

\- Memory consumption.



\### Initial Performance Targets



| ID | Metric | Proposed Target |

|---|---|---|

| TC-PERF-001 | RAM cache lookup | Median below 1 ms |

| TC-PERF-002 | SQLite cache lookup | Median below 10 ms |

| TC-PERF-003 | Text grouping | Median below 5 ms |

| TC-PERF-004 | Single-column OCR | Median below 200 ms |

| TC-PERF-005 | Multi-column OCR | Median below 500 ms |

| TC-PERF-006 | Local processing pipeline | Median below 500 ms |

| TC-PERF-007 | Repeated processing | No sustained unbounded memory growth |



These targets are preliminary engineering goals,

not verified performance guarantees.



External API latency must be reported separately

because it depends on network conditions and

provider response time.



\### Benchmark Methodology



1\. Record hardware and software specifications.

2\. Record the tested Git commit.

3\. Define a fixed set of test images.

4\. Separate cold-start and warm execution.

5\. Execute warm-up iterations.

6\. Repeat each benchmark at least 30 times.

7\. Record minimum, median, mean, maximum, and P95.

8\. Document errors and rejected OCR results.

9\. Compare results against the previous baseline.



End-to-end latency must distinguish intentional

cursor idle delay from processing time.



\## 15. Security Testing



| ID | Test Scenario | Expected Result | Priority |

|---|---|---|---|

| TC-SEC-001 | Inspect repository for API credentials | No hardcoded credentials are present | P0 |

| TC-SEC-002 | Store text containing SQL syntax | Text is handled as data, not executable SQL | P0 |

| TC-SEC-003 | Inspect OCR network behavior | Captured images are not transmitted externally | P0 |

| TC-SEC-004 | Inspect repository for local cache files | Personal translation databases are excluded | P1 |



\## 16. OCR Accuracy Evaluation



OCR confidence and actual recognition accuracy

are different measurements.



A reference dataset will contain test images

with manually verified transcriptions.



\### Character Error Rate (CER)



&#x20;   CER = (S + D + I) / N



Where:



\- S = Character substitutions.

\- D = Character deletions.

\- I = Character insertions.

\- N = Number of reference characters.



Lower CER values indicate better recognition.



\### Exact Match Rate



&#x20;   Exact Match Rate =

&#x20;       Correctly Recognized Samples / Total Samples



The evaluation dataset should include:



\- Horizontal Japanese text.

\- Vertical Japanese text.

\- Multi-column dialogues.

\- Different fonts and text sizes.

\- Complex backgrounds.

\- Furigana.

\- Low-contrast text.

\- Partially truncated text.



Normalization rules must be defined before

calculating accuracy metrics.



\## 17. Test Execution Status



| Status | Description |

|---|---|

| Not Run | Test has not been executed |

| Passed | Actual result matches expected result |

| Failed | Actual result differs from expected result |

| Blocked | Test cannot be executed |

| Skipped | Test intentionally excluded from execution |



All test cases in this document are planned.



Execution results will be recorded separately

in test-results.md.



\## 18. Defect Management



Each detected defect should include:



\- Defect identifier.

\- Related test case.

\- Application version or Git commit.

\- Environment.

\- Severity.

\- Steps to reproduce.

\- Expected result.

\- Actual result.

\- Screenshots or logs.

\- Current status.



\### Severity Classification



| Severity | Description |

|---|---|

| Critical | Crash, data corruption, or security failure |

| High | Major functionality does not work |

| Medium | Partial functionality failure |

| Low | Minor usability or cosmetic issue |



\### Defect Lifecycle



```mermaid

flowchart LR

&#x20;   A\[Open] --> B\[In Progress]

&#x20;   B --> C\[Resolved]

&#x20;   C --> D\[Retest]

&#x20;   D -->|Passed| E\[Closed]

&#x20;   D -->|Failed| A

```



\## 19. Entry Criteria



Testing can begin when:



\- The application builds successfully.

\- Required OCR models are available.

\- Test inputs are prepared.

\- Expected results are defined.

\- The tested version is identified.

\- Required dependencies are configured.



\## 20. Exit Criteria



A test cycle can be considered complete when:



\- All planned P0 tests have been executed and passed.

\- All planned P1 tests have been executed.

\- No unresolved critical defects remain.

\- High-severity defects are resolved or explicitly accepted.

\- Failed tests are documented.

\- Performance results are recorded.

\- Remaining limitations are documented.



\## 21. Automated Testing Roadmap



\- \[ ] Create GameLingo.Tests project.

\- \[ ] Configure xUnit.

\- \[ ] Implement recognition quality tests.

\- \[ ] Implement RAM cache tests.

\- \[ ] Implement text grouping tests.

\- \[ ] Implement CTC decoder tests.

\- \[ ] Implement recognition selector tests.

\- \[ ] Implement SQLite integration tests.

\- \[ ] Implement mocked API tests.

\- \[ ] Configure GitHub Actions.

\- \[ ] Generate code coverage reports.



\## 22. Test Deliverables



\- Software Test Plan.

\- Test Execution Report.

\- Performance Analysis Report.

\- Defect and Known Issues Report.

\- Automated Test Suite.

\- Code Coverage Report.

\- Continuous Integration Results.



\## 23. Revision History



| Version | Description |

|---|---|

| 1.0 | Initial software test plan |



