

\# GameLingo — Software Architecture



\## 1. Document Information



| Property | Value |

|---|---|

| Project | GameLingo |

| Author | Angel Burgos |

| Version | 1.0 |

| Status | Active Development |

| Platform | Windows |

| Language | C# |

| Framework | .NET 10 / WPF |



\## 2. System Overview



GameLingo is a lightweight desktop application designed

to recognize and translate Japanese text displayed in

video games, manga, and other desktop applications.



The system captures screen regions near the mouse cursor,

detects text using ONNX models, performs optical character

recognition (OCR), validates recognition quality, and

displays translated text through a compact overlay.



\## 3. Architectural Objectives



\- Minimize processing latency.

\- Reduce CPU and memory consumption.

\- Support horizontal and vertical Japanese text.

\- Recognize multi-column manga dialogues.

\- Reduce external translation API requests.

\- Maintain modular and maintainable components.

\- Support future offline translation capabilities.



\## 4. System Architecture



GameLingo uses a modular, service-oriented desktop

architecture. Each service is responsible for a specific

stage of the recognition and translation pipeline.



```mermaid

flowchart TD

&#x20;   A\[WPF User Interface] --> B\[Mouse Tracker]

&#x20;   B --> C\[Adaptive Screen Capture]

&#x20;   C --> D\[Text Detection]

&#x20;   D --> E\[Text Region Selection]

&#x20;   E --> F\[Text Grouping]

&#x20;   F --> G\[Text Recognition]

&#x20;   G --> H\[Recognition Selector]

&#x20;   H --> I\[Quality Validation]

&#x20;   I --> J\[Translation Pipeline]

&#x20;   J --> K\[RAM Cache]

&#x20;   K -->|Cache Miss| L\[SQLite Cache]

&#x20;   L -->|Cache Miss| M\[DeepL API]

&#x20;   K -->|Cache Hit| N\[Translation Overlay]

&#x20;   L -->|Cache Hit| N

&#x20;   M --> N

```



\## 5. Component Responsibilities



| Component | Responsibility |

|---|---|

| MainWindow | User interface and pipeline coordination |

| MouseTracker | Tracks cursor position |

| ScreenCaptureService | Captures screen regions |

| AdaptiveDetectionService | Coordinates adaptive text detection |

| AdaptiveCaptureService | Calculates expanded capture regions |

| TextDetectionService | Executes ONNX text detection |

| TextPostprocessor | Extracts text bounding boxes |

| TextRegionMerger | Merges fragmented text regions |

| TextBlockSelector | Selects text near the cursor |

| TextGroupService | Groups related vertical text columns |

| TextRecognitionService | Executes OCR inference |

| VerticalTextPreprocessor | Reconstructs vertical text |

| CTCDecoder | Decodes recognition model output |

| RecognitionSelector | Selects the preferred OCR result |

| RecognitionQualityService | Validates recognition confidence |

| TranslationCacheService | Manages in-memory LRU cache |

| SqliteTranslationCacheService | Manages persistent translations |

| DeepLTranslationService | Provides online translation |



\## 6. OCR Processing Pipeline



\### 6.1 Screen Capture



The application monitors the mouse cursor and captures

a screen region after the cursor remains stationary.



The initial capture size is 320 × 320 pixels, subject

to screen boundaries.



Adaptive capture expands the region when the selected

text appears to extend beyond its current boundaries.



\### 6.2 Text Detection



An ONNX detection model identifies potential text regions

within the captured image.



OpenCV processes the detection output and generates

bounding boxes representing detected text.



\### 6.3 Text Grouping



TextGroupService groups compatible vertical columns

using geometric properties:



\- Column width similarity.

\- Horizontal distance.

\- Vertical overlap.

\- Column alignment.

\- Dynamic spacing estimation.



Japanese vertical columns are ordered from right to left.



Each column is recognized individually before the

recognized results are combined into a dialogue.



\### 6.4 Text Recognition



The recognition model converts detected text images

into character sequences.



Horizontal text is processed directly.



Vertical text supports two recognition methods:



1\. Image rotation.

2\. Character segmentation and reconstruction.



The recognition selector evaluates candidate results

using confidence, character coverage, and text quality.



\### 6.5 Quality Validation



Recognition results are classified into three categories:



| Category | Behavior |

|---|---|

| Rejected | Do not translate or cache |

| Temporary | Allow translation and RAM caching |

| Persistent | Allow translation and persistent caching |



This mechanism reduces unnecessary API requests and

limits the persistence of low-confidence OCR results.



\## 7. Translation Architecture



GameLingo uses a hybrid caching strategy to reduce

translation latency and external API usage.



```mermaid

flowchart TD

&#x20;   A\[Recognized Text] --> B{RAM Cache Hit?}

&#x20;   B -->|Yes| G\[Return Translation]

&#x20;   B -->|No| C{SQLite Cache Hit?}

&#x20;   C -->|Yes| F\[Update RAM Cache]

&#x20;   C -->|No| D\[DeepL API]

&#x20;   D --> E\[Store According to Quality Policy]

&#x20;   E --> G

&#x20;   F --> G

```



\### 7.1 In-Memory Cache



\- Least Recently Used eviction strategy.

\- Configured capacity: 5,000 entries.

\- Fast access to frequently translated text.

\- Volatile storage.



\### 7.2 Persistent Cache



\- SQLite database.

\- Configured capacity: 100,000 entries.

\- Translation reuse across application sessions.

\- Parameterized database queries.

\- Access-based eviction strategy.



\### 7.3 External Translation



DeepL provides online translation capabilities.



API credentials are retrieved from an environment

variable instead of being embedded in the source code.



External translation is requested when a valid

translation is not available in the local caches.



\## 8. Technology Stack



| Technology | Purpose |

|---|---|

| C# | Application development |

| .NET 10 | Application runtime |

| WPF | Desktop user interface |

| ONNX Runtime | Local AI model inference |

| OpenCV / OpenCvSharp | Image processing |

| SQLite | Persistent translation storage |

| DeepL API | Online machine translation |

| Git | Version control |

| GitHub | Repository hosting and documentation |



\## 9. Architectural Design Decisions



| Decision | Rationale |

|---|---|

| Local OCR inference | Reduce network dependency |

| Adaptive screen capture | Avoid unnecessary full-screen processing |

| Multi-column recognition | Improve manga dialogue translation |

| Dual vertical OCR methods | Handle different vertical text layouts |

| Confidence validation | Reduce invalid translation requests |

| Hybrid caching | Reduce latency and API consumption |

| Modular services | Improve maintainability and testability |

| Environment variables | Avoid hardcoded API credentials |



\## 10. Non-Functional Requirements



\### Performance



The application should minimize recognition and

translation latency while maintaining acceptable

recognition quality.



\### Maintainability



Components should have clearly defined responsibilities

and support independent modification.



\### Reliability



Invalid OCR results should be rejected before

translation and persistent storage.



\### Security



API credentials must not be committed to the repository.



\### Testability



Deterministic components should support isolated

unit testing without requiring external APIs.



\## 11. Current Limitations



\- Text grouping relies on geometric heuristics.

\- Speech bubble boundaries are not explicitly detected.

\- OCR confidence does not guarantee character accuracy.

\- Vertical recognition may require two model inferences.

\- OCR processing is not fully asynchronous.

\- Online translation requires an internet connection.

\- Offline translation is not yet implemented.

\- Automated test coverage is not yet established.



\## 12. Future Architecture Improvements



\- Conditional OCR inference.

\- Background OCR processing.

\- Speech bubble boundary detection.

\- Group-aware adaptive capture.

\- Offline translation engine.

\- Improved dependency management.

\- Automated unit and integration testing.

\- Continuous integration with GitHub Actions.



\## 13. Revision History



| Version | Description |

|---|---|

| 1.0 | Initial architecture documentation |



