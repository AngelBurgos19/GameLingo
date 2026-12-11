

\# GameLingo — Technical Design



\## 1. Document Information



| Property | Value |

|---|---|

| Project | GameLingo |

| Author | Angel Burgos |

| Version | 1.0 |

| Status | Active Development |

| Related Document | \[Software Architecture](architecture.md) |



\## 2. Purpose



This document describes the algorithms, implementation

strategies, engineering decisions, and technical

trade-offs used in GameLingo.



The primary design objective is to balance OCR quality,

processing latency, resource consumption, and

translation costs.



\## 3. Mouse Tracking and Processing Control



\### Problem



Continuous screen capture and OCR inference can cause

unnecessary CPU usage and repeated processing.



\### Solution



The application monitors the cursor position using

a periodic timer and waits until the cursor remains

stationary before starting text recognition.



\### Configuration



| Parameter | Value |

|---|---|

| Tracking interval | 50 ms |

| Cursor idle threshold | 300 ms |



\### Benefits



\- Reduces unnecessary screen captures.

\- Avoids processing while the cursor is moving.

\- Reduces redundant OCR operations.



\### Trade-offs



The idle threshold introduces an intentional delay

before recognition begins.



\## 4. Adaptive Screen Capture



\### Problem



A fixed capture region may truncate long text lines.

Capturing the entire screen increases processing costs.



\### Solution



GameLingo starts with a small capture region centered

around the cursor and expands it when the detected

text approaches the capture boundaries.



\### Configuration



| Parameter | Value |

|---|---|

| Initial capture width | 320 px |

| Initial capture height | 320 px |

| Maximum expansion attempts | 2 |

| Maximum longitudinal capture size | 1600 px |



\### Algorithm



1\. Capture the initial screen region.

2\. Execute text detection.

3\. Select the text region nearest to the cursor.

4\. Estimate text orientation and character size.

5\. Evaluate proximity to capture boundaries.

6\. Calculate an expanded capture region if necessary.

7\. Repeat text detection.

8\. Validate the new region against the previous region.

9\. Accept the expansion only if it improves the result.



```mermaid

flowchart TD

&#x20;   A\[Initial Capture] --> B\[Text Detection]

&#x20;   B --> C\[Select Text Region]

&#x20;   C --> D{Expansion Required?}

&#x20;   D -->|No| H\[Return Detection Result]

&#x20;   D -->|Yes| E\[Calculate Expanded Region]

&#x20;   E --> F\[Repeat Detection]

&#x20;   F --> G{Improved Result?}

&#x20;   G -->|No| H

&#x20;   G -->|Yes| I{Attempt Limit Reached?}

&#x20;   I -->|Yes| H

&#x20;   I -->|No| D

```



\### Design Comparison



| Strategy | Pixels per Initial Capture |

|---|---:|

| Previous 480 x 480 capture | 230400 |

| Current 320 x 320 capture | 102400 |



The current initial capture contains approximately

55.56% fewer pixels.



This is a theoretical reduction in image size,

not a measured reduction in total execution time.



\### Trade-offs



\- Smaller captures may exclude neighboring text.

\- Additional detection attempts increase latency.

\- Current expansion primarily follows the selected

&#x20; text orientation rather than the complete dialogue.



\## 5. Text Detection and Postprocessing



\### Implementation



Text detection is performed locally using ONNX Runtime.



OpenCV processes the model output to extract text

regions from the probability map.



\### Processing Steps



1\. Prepare the captured image.

2\. Align input dimensions to model requirements.

3\. Normalize image channels.

4\. Execute ONNX inference.

5\. Convert the probability map into a binary mask.

6\. Extract contours.

7\. Generate bounding rectangles.

8\. Merge compatible vertical text fragments.

9\. Apply padding and screen boundary validation.



\### Design Rationale



Local inference avoids sending captured screen images

to an external OCR provider.



Only recognized text is sent to the online translation

provider when required.



\## 6. Text Region Selection



\### Problem



A screen capture may contain several unrelated

text regions.



\### Solution



The application calculates the distance between

the cursor and each detected bounding rectangle.



For a cursor position (x, y):



\- dx represents horizontal distance to the rectangle.

\- dy represents vertical distance to the rectangle.



The Euclidean distance is calculated as:



&#x20;   distance = sqrt(dx² + dy²)



A cursor inside a rectangle has a distance of zero.



When distances are equal, the smaller region

is preferred.



\### Benefits



\- Supports cursor-based interaction.

\- Avoids recognizing every detected region.

\- Reduces unnecessary OCR inference.



\## 7. Multi-Column Dialogue Grouping



\### Problem



Japanese manga frequently contains dialogues

distributed across multiple vertical columns.



Recognizing individual columns independently can

produce incomplete sentences and poor translations.



\### Solution



TextGroupService groups geometrically compatible

columns around the selected text region.



\### Current Grouping Parameters



| Parameter | Value |

|---|---:|

| Minimum vertical aspect ratio | 1.50 |

| Minimum width similarity | 0.70 |

| Minimum vertical overlap | 0.55 |

| Minimum anchor overlap | 0.45 |

| Maximum normalized horizontal gap | 0.55 |

| Maximum normalized center distance | 1.65 |

| Maximum normalized top offset | 1.50 |

| Maximum horizontal overlap | 0.35 |

| Dynamic spacing tolerance | 1.35 |

| Maximum columns | 12 |



\### Grouping Algorithm



1\. Select the initial text column.

2\. Filter incompatible text regions.

3\. Exclude potential furigana regions.

4\. Evaluate neighboring columns.

5\. Validate compatibility with the original column.

6\. Reject abnormal column spacing.

7\. Expand the group from its outer columns.

8\. Sort columns from right to left.



\### Reading Order



Vertical Japanese dialogue is processed from

right to left, with characters within each

column read from top to bottom.



Each column is recognized individually.

The resulting strings are combined before translation.



\### Design Evolution



\#### Version 1



Columns could be added when compatible with any

existing group member.



This approach could create a chain of compatible

regions spanning unrelated dialogues.



\#### Version 2



Introduces stricter geometric constraints,

anchor validation, outer-column expansion,

and dynamic spacing estimation.



\### Known Limitations



\- Geometric grouping does not identify physical

&#x20; speech bubble boundaries.

\- Short or misaligned columns may be excluded.

\- Closely positioned dialogues may still be merged.

\- Furigana detection is heuristic.



\## 8. Vertical Text Recognition



\### Problem



Japanese vertical text cannot always be recognized

reliably using a horizontal text recognition pipeline.



\### Method A: Rotation



Rotate the vertical text image into a horizontal

orientation before recognition.



Advantages:



\- Simple implementation.

\- Low preprocessing overhead.



Disadvantages:



\- Individual characters may have an unfavorable

&#x20; orientation for the recognition model.



\### Method B: Character Reconstruction



Segment vertical text into individual character

regions and reconstruct them horizontally.



Processing steps:



1\. Convert the image to grayscale.

2\. Apply binary thresholding.

3\. Identify foreground boundaries.

4\. Estimate character size.

5\. Calculate horizontal projection profiles.

6\. Identify character segments.

7\. Merge small fragments.

8\. Split oversized segments.

9\. Reconstruct a horizontal image.

10\. Execute OCR inference.



Advantages:



\- Preserves upright character orientation.

\- Can recover characters missed by rotation.



Disadvantages:



\- Additional preprocessing cost.

\- Sensitive to segmentation errors.

\- May incorrectly split or merge characters.



\## 9. OCR Candidate Selection



\### Problem



Neither vertical recognition method consistently

produces the best result.



\### Solution



RecognitionSelector evaluates both candidates

using a weighted scoring function.



\### Scoring Model



&#x20;   Score = 0.40 × AverageConfidence

&#x20;         + 0.15 × MinimumConfidence

&#x20;         + 0.35 × CharacterCoverage

&#x20;         + 0.10 × TextQuality



All scoring components are normalized to the

range from zero to one.



\### Character Coverage



&#x20;   Coverage = min(Recognized, Estimated)

&#x20;            / max(Recognized, Estimated)



This penalizes both missing and excessive

recognized characters.



When a character estimate is unavailable,

the remaining scoring weights are normalized.



\### Text Quality



Text quality evaluates the presence of invalid

or unsupported Unicode character categories.



It does not evaluate grammar or semantic correctness.



\### Selection Policy



The reconstruction candidate replaces the rotation

candidate when its score exceeds the rotation

score by more than 0.02.



Empty recognition results are handled separately.



\### Trade-offs



\- Evaluating both methods increases inference cost.

\- Estimated character counts may be incorrect.

\- High confidence does not guarantee OCR accuracy.

\- Scoring weights require empirical validation.



\## 10. CTC Decoding



The recognition model produces character

probabilities across multiple time steps.



Connectionist Temporal Classification (CTC)

decoding converts these probabilities into text.



\### Decoding Steps



1\. Identify the highest-probability class

&#x20;  for each time step.

2\. Collapse consecutive repeated classes.

3\. Remove blank tokens.

4\. Map class indices to dictionary characters.

5\. Calculate character-level confidence.

6\. Calculate average and minimum confidence.



\### Performance Strategy



Contiguous tensor memory is accessed using

ReadOnlySpan to reduce multidimensional indexing

overhead during decoding.



\### Assumption



The current optimized decoder expects probability

outputs from the configured recognition model.



A model producing raw logits would require

additional probability normalization.



\## 11. Recognition Quality Validation



\### Problem



Low-quality OCR results can generate incorrect

translations, unnecessary API requests, and

persistent cache pollution.



\### Solution



Recognition results are classified using average

and minimum character confidence.



| Quality | Average Confidence | Minimum Confidence |

|---|---:|---:|

| Rejected | Below 75% | Or below 40% |

| Persistent | At least 90% | And at least 70% |

| Temporary | Remaining accepted results | |



\### Storage Policy



| Quality | Translate | RAM Cache | SQLite Write |

|---|---|---|---|

| Rejected | No | No | No |

| Temporary | Yes | Yes | No |

| Persistent | Yes | Yes | Yes |



For multi-column dialogues, individual column

quality is also evaluated.



A rejected column prevents translation of the

incomplete dialogue.



\### Limitations



Confidence thresholds are experimental.



Recognition confidence must not be interpreted

as measured character recognition accuracy.



\## 12. Translation Cache Design



\### Problem



Repeated translation requests increase latency

and external API consumption.



\### Solution



A two-level cache stores previously translated text.



\### Cache Key



Each translation is identified by:



&#x20;   (OriginalText, SourceLanguage, TargetLanguage)



This prevents collisions between translations

using different language combinations.



\### Level 1: RAM Cache



| Property | Value |

|---|---|

| Capacity | 5000 entries |

| Eviction | Least Recently Used |

| Persistence | No |



The cache combines a dictionary and a linked list

to support efficient lookup and eviction.



Expected lookup complexity: O(1).



\### Level 2: SQLite Cache



| Property | Value |

|---|---|

| Configured capacity | 100000 entries |

| Persistence | Yes |

| Journal mode | WAL |

| Eviction | Access-based |



The database uses parameterized queries and

a unique translation key.



\### Cache Flow



```mermaid

flowchart TD

&#x20;   A\[Validated OCR Text] --> B{RAM Hit?}

&#x20;   B -->|Yes| H\[Return Translation]

&#x20;   B -->|No| C{SQLite Hit?}

&#x20;   C -->|Yes| D\[Update RAM Cache]

&#x20;   D --> H

&#x20;   C -->|No| E\[DeepL API]

&#x20;   E --> F\[Update RAM Cache]

&#x20;   F --> G{Persistent Quality?}

&#x20;   G -->|Yes| I\[Update SQLite]

&#x20;   G -->|No| H

&#x20;   I --> H

```



The diagram represents logical cache behavior,

not exact asynchronous execution timing.



\## 13. Error Handling and Cancellation



The application must handle failures without

displaying stale or unrelated translations.



Current strategies include:



\- Canceling pending translation requests.

\- Validating cursor position before displaying results.

\- Rejecting empty OCR results.

\- Rejecting low-confidence recognition.

\- Handling translation API failures.

\- Disposing image and inference resources.



\### Current Limitation



OCR inference is not fully asynchronous.



Cancellation checks do not necessarily interrupt

an ONNX inference that is already executing.



\## 14. Security and Privacy



\- API credentials are stored in environment variables.

\- Captured images are processed locally.

\- Recognized text may be transmitted to DeepL.

\- Persistent translations are stored locally in SQLite.

\- API credentials and local cache databases must

&#x20; not be committed to the repository.



Local caching may retain recognized text between

application sessions.



\## 15. Engineering Trade-offs



| Decision | Benefit | Trade-off |

|---|---|---|

| Small initial capture | Less image processing | Potential incomplete text |

| Adaptive expansion | Improved text coverage | Additional detection passes |

| Dual vertical OCR | More recognition candidates | Higher processing latency |

| Geometric grouping | Lightweight implementation | Possible grouping errors |

| Confidence filtering | Reduced cache pollution | Valid text may be rejected |

| RAM caching | Fast translation retrieval | Memory consumption |

| SQLite caching | Persistent translation reuse | Database access overhead |

| Online translation | External translation capability | Network dependency |



\## 16. Validation Strategy



The following components are candidates for

deterministic automated testing:



\- TextBlockSelector.

\- TextGroupService.

\- RecognitionSelector.

\- RecognitionQualityService.

\- CTCDecoder.

\- TranslationCacheService.

\- AdaptiveCaptureService.



Model accuracy, visual behavior, and external API

integration require additional validation methods.



Detailed test cases will be defined in the test plan.



\## 17. Future Technical Improvements



\- Conditional vertical OCR inference.

\- Group-aware adaptive screen capture.

\- Speech bubble boundary detection.

\- Background OCR processing.

\- Improved cancellation handling.

\- Offline translation.

\- Automated regression testing.

\- Continuous integration.



\## 18. Revision History



| Version | Description |

|---|---|

| 1.0 | Initial technical design documentation |



