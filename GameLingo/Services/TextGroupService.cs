
using System;
using System.Collections.Generic;
using System.Diagnostics;
using OpenCvSharp;

namespace GameLingo.Services
{
    public static class TextGroupService
    {
        private const double VerticalRatio = 1.5;

        private const double MinWidthSimilarity = 0.70;
        private const double MinVerticalOverlap = 0.55;
        private const double MinAnchorOverlap = 0.45;

        private const double MaxHorizontalGap = 0.55;
        private const double MaxCenterDistance = 1.65;
        private const double MinCenterDistance = 0.65;

        private const double MaxTopOffset = 1.50;
        private const double MaxHorizontalOverlap = 0.35;

        private const double SpacingTolerance = 1.35;
        private const double MinSpacingTolerance = 0.15;

        private const int MaxColumns = 12;

        public static List<Rect> Group(
            IEnumerable<Rect> regions,
            Rect selected)
        {
            ArgumentNullException.ThrowIfNull(regions);

            var stopwatch = Stopwatch.StartNew();

            var group = new List<Rect>
            {
                selected
            };

            if (!IsVertical(selected))
                return group;

            var candidates = new List<Rect>();

            foreach (var region in regions)
            {
                if (region.Equals(selected))
                    continue;

                if (!IsVertical(region))
                    continue;

                if (!HasSimilarWidth(selected, region))
                    continue;

                if (IsPossibleFurigana(selected, region))
                    continue;

                candidates.Add(region);
            }

            var acceptedSpacing = new List<double>();

            Debug.WriteLine(
                "========== TEXT GROUP V2 =========="
            );

            Debug.WriteLine(
                $"[TextGroup] Candidates: {candidates.Count}"
            );

            while (group.Count < MaxColumns)
            {
                Rect leftmost = GetLeftmost(group);
                Rect rightmost = GetRightmost(group);

                double typicalSpacing =
                    CalculateMedian(acceptedSpacing);

                Rect? bestCandidate = null;

                double bestScore =
                    double.NegativeInfinity;

                double bestSpacing = 0;

                foreach (var candidate in candidates)
                {
                    if (group.Contains(candidate))
                        continue;

                    double candidateCenter =
                        CenterX(candidate);

                    Rect neighbor;

                    // Expand only from the outer columns.
                    if (candidateCenter < CenterX(leftmost))
                    {
                        neighbor = leftmost;
                    }
                    else if (
                        candidateCenter > CenterX(rightmost))
                    {
                        neighbor = rightmost;
                    }
                    else
                    {
                        continue;
                    }

                    // Prevent vertical drift.
                    if (!IsCompatibleWithAnchor(
                        selected,
                        candidate))
                    {
                        continue;
                    }

                    if (!CanGroup(neighbor, candidate))
                        continue;

                    if (OverlapsExistingColumn(
                        group,
                        candidate))
                    {
                        continue;
                    }

                    double spacing =
                        CalculateNormalizedSpacing(
                            neighbor,
                            candidate
                        );

                    // Reject abnormal spacing.
                    if (acceptedSpacing.Count > 0)
                    {
                        double maximumSpacing = Math.Max(
                            typicalSpacing * SpacingTolerance,
                            typicalSpacing + MinSpacingTolerance
                        );

                        if (spacing > maximumSpacing)
                        {
                            Debug.WriteLine(
                                $"[TextGroup] Rejected gap: " +
                                $"{spacing:F2} > " +
                                $"{maximumSpacing:F2}"
                            );

                            continue;
                        }
                    }

                    double score = CalculateScore(
                        selected,
                        neighbor,
                        candidate
                    );

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestCandidate = candidate;
                        bestSpacing = spacing;
                    }
                }

                if (!bestCandidate.HasValue)
                    break;

                Rect accepted = bestCandidate.Value;

                group.Add(accepted);
                acceptedSpacing.Add(bestSpacing);

                Debug.WriteLine(
                    $"[TextGroup] Accepted: " +
                    $"X={accepted.X}, Y={accepted.Y}, " +
                    $"W={accepted.Width}, H={accepted.Height}, " +
                    $"Spacing={bestSpacing:F2}, " +
                    $"Score={bestScore:F2}"
                );
            }

            // Japanese reading order: right to left.
            group.Sort((a, b) =>
                CenterX(b).CompareTo(CenterX(a))
            );

            stopwatch.Stop();

            Debug.WriteLine(
                $"[TextGroup] Columns: {group.Count}"
            );

            Debug.WriteLine(
                $"[TextGroup] Median spacing: " +
                $"{CalculateMedian(acceptedSpacing):F2}"
            );

            for (int i = 0; i < group.Count; i++)
            {
                Rect region = group[i];

                Debug.WriteLine(
                    $"[TextGroup] Column {i + 1}: " +
                    $"X={region.X}, Y={region.Y}, " +
                    $"W={region.Width}, H={region.Height}"
                );
            }

            Debug.WriteLine(
                $"[TextGroup] Grouping time: " +
                $"{stopwatch.Elapsed.TotalMilliseconds:F3} ms"
            );

            return group;
        }

        private static bool IsVertical(Rect region)
        {
            return region.Width > 0 &&
                   region.Height >=
                   region.Width * VerticalRatio;
        }

        private static double CenterX(Rect region)
        {
            return region.X + region.Width / 2.0;
        }

        private static double AverageWidth(Rect a, Rect b)
        {
            return (a.Width + b.Width) / 2.0;
        }

        private static double WidthSimilarity(Rect a, Rect b)
        {
            double maxWidth = Math.Max(a.Width, b.Width);

            if (maxWidth <= 0)
                return 0;

            return Math.Min(a.Width, b.Width) / maxWidth;
        }

        private static bool HasSimilarWidth(Rect a, Rect b)
        {
            return WidthSimilarity(a, b) >=
                   MinWidthSimilarity;
        }

        private static bool IsPossibleFurigana(
            Rect anchor,
            Rect candidate)
        {
            return candidate.Width < anchor.Width * 0.75 &&
                   candidate.Height < anchor.Height * 0.65;
        }

        private static bool IsCompatibleWithAnchor(
            Rect anchor,
            Rect candidate)
        {
            if (!HasSimilarWidth(anchor, candidate))
                return false;

            double overlap = CalculateVerticalOverlap(
                anchor,
                candidate
            );

            if (overlap < MinAnchorOverlap)
                return false;

            double topOffset = Math.Abs(
                anchor.Y - candidate.Y
            );

            double averageWidth = AverageWidth(
                anchor,
                candidate
            );

            return topOffset <=
                   averageWidth * MaxTopOffset;
        }

        private static bool CanGroup(Rect a, Rect b)
        {
            if (!HasSimilarWidth(a, b))
                return false;

            double averageWidth = AverageWidth(a, b);

            if (averageWidth <= 0)
                return false;

            double centerDistance = Math.Abs(
                CenterX(a) - CenterX(b)
            );

            if (centerDistance <
                averageWidth * MinCenterDistance)
            {
                return false;
            }

            if (centerDistance >
                averageWidth * MaxCenterDistance)
            {
                return false;
            }

            int horizontalGap = Math.Max(
                0,
                Math.Max(a.X, b.X) -
                Math.Min(a.Right, b.Right)
            );

            if (horizontalGap >
                averageWidth * MaxHorizontalGap)
            {
                return false;
            }

            return CalculateVerticalOverlap(a, b) >=
                   MinVerticalOverlap;
        }

        private static bool OverlapsExistingColumn(
            IReadOnlyList<Rect> group,
            Rect candidate)
        {
            foreach (var member in group)
            {
                int overlap = Math.Max(
                    0,
                    Math.Min(member.Right, candidate.Right) -
                    Math.Max(member.X, candidate.X)
                );

                double minWidth = Math.Min(
                    member.Width,
                    candidate.Width
                );

                if (minWidth <= 0)
                    continue;

                double overlapRatio = overlap / minWidth;

                if (overlapRatio > MaxHorizontalOverlap)
                    return true;
            }

            return false;
        }

        private static double CalculateVerticalOverlap(
            Rect a,
            Rect b)
        {
            int overlap = Math.Max(
                0,
                Math.Min(a.Bottom, b.Bottom) -
                Math.Max(a.Y, b.Y)
            );

            int minHeight = Math.Min(
                a.Height,
                b.Height
            );

            if (minHeight <= 0)
                return 0;

            return (double)overlap / minHeight;
        }

        private static double CalculateNormalizedSpacing(
            Rect a,
            Rect b)
        {
            double distance = Math.Abs(
                CenterX(a) - CenterX(b)
            );

            return distance /
                   Math.Max(1.0, AverageWidth(a, b));
        }

        private static double CalculateScore(
            Rect anchor,
            Rect neighbor,
            Rect candidate)
        {
            double neighborOverlap =
                CalculateVerticalOverlap(
                    neighbor,
                    candidate
                );

            double anchorOverlap =
                CalculateVerticalOverlap(
                    anchor,
                    candidate
                );

            double similarity =
                WidthSimilarity(anchor, candidate);

            double spacing =
                CalculateNormalizedSpacing(
                    neighbor,
                    candidate
                );

            double topOffset =
                Math.Abs(anchor.Y - candidate.Y) /
                Math.Max(1.0, AverageWidth(anchor, candidate));

            return neighborOverlap * 2.0 +
                   anchorOverlap +
                   similarity -
                   spacing * 0.75 -
                   topOffset * 0.25;
        }

        private static double CalculateMedian(
            List<double> values)
        {
            if (values.Count == 0)
                return 0;

            var sorted = new List<double>(values);

            sorted.Sort();

            int middle = sorted.Count / 2;

            if (sorted.Count % 2 == 0)
            {
                return (
                    sorted[middle - 1] +
                    sorted[middle]
                ) / 2.0;
            }

            return sorted[middle];
        }

        private static Rect GetLeftmost(
            IReadOnlyList<Rect> group)
        {
            Rect result = group[0];

            foreach (var region in group)
            {
                if (CenterX(region) < CenterX(result))
                    result = region;
            }

            return result;
        }

        private static Rect GetRightmost(
            IReadOnlyList<Rect> group)
        {
            Rect result = group[0];

            foreach (var region in group)
            {
                if (CenterX(region) > CenterX(result))
                    result = region;
            }

            return result;
        }

        public static Rect GetBounds(
            IReadOnlyList<Rect> group)
        {
            if (group.Count == 0)
                return new Rect(0, 0, 0, 0);

            int left = group[0].X;
            int top = group[0].Y;
            int right = group[0].Right;
            int bottom = group[0].Bottom;

            foreach (var region in group)
            {
                left = Math.Min(left, region.X);
                top = Math.Min(top, region.Y);

                right = Math.Max(right, region.Right);
                bottom = Math.Max(bottom, region.Bottom);
            }

            return new Rect(
                left,
                top,
                right - left,
                bottom - top
            );
        }
    }
}
