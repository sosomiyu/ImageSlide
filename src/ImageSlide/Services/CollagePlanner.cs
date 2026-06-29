using System.Windows;
using ImageSlide.Models;
using Size = System.Windows.Size;

namespace ImageSlide.Services;

public sealed class CollagePlanner
{
    private const double Gap = 0;
    private const double Outer = 0;

    private static IReadOnlyList<CollageSlot> One(Size size)
    {
        return [new CollageSlot(new Rect(0, 0, size.Width, size.Height), 0)];
    }

    public IReadOnlyList<CollageSlot> Plan(Size canvasSize, IReadOnlyList<ImageAsset> assets, int variant)
    {
        return Plan(canvasSize, assets, variant, CollageLayoutStyle.Mix);
    }

    public IReadOnlyList<CollageSlot> Plan(Size canvasSize, IReadOnlyList<ImageAsset> assets, int variant, CollageLayoutStyle style)
    {
        if (assets.Count == 0 || canvasSize.Width <= 0 || canvasSize.Height <= 0)
        {
            return [];
        }

        var safe = new Size(Math.Max(100, canvasSize.Width - Outer * 2), Math.Max(100, canvasSize.Height - Outer * 2));
        var slots = style == CollageLayoutStyle.VerticalStrip
            ? VerticalStrip(safe, assets.Count)
            : BestMixLayout(safe, assets, variant);

        return AssignAssetsToMatchingSlots(slots, assets)
            .Select(slot => slot with { Bounds = new Rect(slot.Bounds.X + Outer, slot.Bounds.Y + Outer, slot.Bounds.Width, slot.Bounds.Height) })
            .ToList();
    }

    private static IReadOnlyList<CollageSlot> VerticalStrip(Size size, int count)
    {
        var visibleCount = Math.Clamp(count, 1, 6);
        var width = (size.Width - Gap * (visibleCount - 1)) / visibleCount;
        var slots = new List<CollageSlot>(visibleCount);
        for (var i = 0; i < visibleCount; i++)
        {
            var insetTop = 0;
            var insetBottom = 0;
            slots.Add(new CollageSlot(
                new Rect(i * (width + Gap), insetTop, width, size.Height - insetTop - insetBottom),
                i));
        }

        return slots;
    }

    private static IReadOnlyList<CollageSlot> BestMixLayout(Size size, IReadOnlyList<ImageAsset> assets, int variant)
    {
        if (assets.Count == 1)
        {
            return One(size);
        }

        var candidates = CreateMixCandidates(size, Math.Clamp(assets.Count, 1, 6), variant);
        return candidates
            .OrderBy(candidate => ScoreLayout(candidate, assets))
            .First();
    }

    private static IReadOnlyList<IReadOnlyList<CollageSlot>> CreateMixCandidates(Size size, int count, int variant)
    {
        return count switch
        {
            2 => [Two(size, variant), Two(size, variant + 1), VerticalStrip(size, count)],
            3 => [Three(size, variant), Three(size, variant + 1), VerticalStrip(size, count)],
            4 => [Four(size, variant), Four(size, variant + 1), VerticalStrip(size, count)],
            5 => [Five(size, variant), Five(size, variant + 1), VerticalStrip(size, count)],
            _ => [Six(size, variant), Six(size, variant + 1), VerticalStrip(size, count)]
        };
    }

    private static double ScoreLayout(IReadOnlyList<CollageSlot> slots, IReadOnlyList<ImageAsset> assets)
    {
        var assigned = AssignAssetsToMatchingSlots(slots, assets);
        var score = 0.0;
        foreach (var slot in assigned)
        {
            var asset = assets[slot.AssetIndex];
            var slotRatio = slot.Bounds.Height <= 0 ? 1 : slot.Bounds.Width / slot.Bounds.Height;
            var aspectPenalty = Math.Abs(Math.Log(Math.Max(0.01, asset.AspectRatio) / Math.Max(0.01, slotRatio)));
            var fillScale = Math.Max(slot.Bounds.Width / asset.PixelWidth, slot.Bounds.Height / asset.PixelHeight);
            var visibleWidth = Math.Min(asset.PixelWidth, slot.Bounds.Width / fillScale);
            var visibleHeight = Math.Min(asset.PixelHeight, slot.Bounds.Height / fillScale);
            var visibleFraction = (visibleWidth * visibleHeight) / Math.Max(1, asset.PixelWidth * asset.PixelHeight);
            score += aspectPenalty + (1 - visibleFraction) * 1.4;
        }

        return score;
    }

    private static IReadOnlyList<CollageSlot> Two(Size size, int variant)
    {
        if (variant % 2 == 0)
        {
            var heroWidth = size.Width * 0.62;
            return
            [
                new CollageSlot(new Rect(0, 0, heroWidth, size.Height), 0),
                new CollageSlot(new Rect(heroWidth + Gap, 0, size.Width - heroWidth - Gap, size.Height), 1)
            ];
        }

        var heroHeight = size.Height * 0.64;
        return
        [
            new CollageSlot(new Rect(0, 0, size.Width, heroHeight), 0),
            new CollageSlot(new Rect(0, heroHeight + Gap, size.Width, size.Height - heroHeight - Gap), 1)
        ];
    }

    private static IReadOnlyList<CollageSlot> Three(Size size, int variant)
    {
        if (variant % 2 == 0)
        {
            var heroWidth = size.Width * 0.58;
            var sideHeight = (size.Height - Gap) / 2;
            return
            [
                new CollageSlot(new Rect(0, 0, heroWidth, size.Height), 0),
                new CollageSlot(new Rect(heroWidth + Gap, 0, size.Width - heroWidth - Gap, sideHeight), 1),
                new CollageSlot(new Rect(heroWidth + Gap, sideHeight + Gap, size.Width - heroWidth - Gap, sideHeight), 2)
            ];
        }

        var topHeight = size.Height * 0.56;
        var lowerWidth = (size.Width - Gap) / 2;
        return
        [
            new CollageSlot(new Rect(0, 0, size.Width, topHeight), 0),
            new CollageSlot(new Rect(0, topHeight + Gap, lowerWidth, size.Height - topHeight - Gap), 1),
            new CollageSlot(new Rect(lowerWidth + Gap, topHeight + Gap, lowerWidth, size.Height - topHeight - Gap), 2)
        ];
    }

    private static IReadOnlyList<CollageSlot> Four(Size size, int variant)
    {
        if (variant % 2 == 0)
        {
            var heroWidth = size.Width * 0.56;
            var rightWidth = size.Width - heroWidth - Gap;
            var rightHeight = (size.Height - Gap * 2) / 3;
            return
            [
                new CollageSlot(new Rect(0, 0, heroWidth, size.Height), 0),
                new CollageSlot(new Rect(heroWidth + Gap, 0, rightWidth, rightHeight), 1),
                new CollageSlot(new Rect(heroWidth + Gap, rightHeight + Gap, rightWidth, rightHeight), 2),
                new CollageSlot(new Rect(heroWidth + Gap, (rightHeight + Gap) * 2, rightWidth, rightHeight), 3)
            ];
        }

        var topHeight = size.Height * 0.60;
        var topWidth = (size.Width - Gap) / 2;
        var bottomWidth = (size.Width - Gap * 2) / 3;
        return
        [
            new CollageSlot(new Rect(0, 0, topWidth, topHeight), 0),
            new CollageSlot(new Rect(topWidth + Gap, 0, topWidth, topHeight), 1),
            new CollageSlot(new Rect(0, topHeight + Gap, bottomWidth, size.Height - topHeight - Gap), 2),
            new CollageSlot(new Rect(bottomWidth + Gap, topHeight + Gap, bottomWidth * 2 + Gap, size.Height - topHeight - Gap), 3)
        ];
    }

    private static IReadOnlyList<CollageSlot> Five(Size size, int variant)
    {
        if (variant % 2 == 0)
        {
            var heroWidth = size.Width * 0.48;
            var rightWidth = size.Width - heroWidth - Gap;
            var halfHeight = (size.Height - Gap) / 2;
            var smallWidth = (rightWidth - Gap) / 2;
            return
            [
                new CollageSlot(new Rect(0, 0, heroWidth, size.Height * 0.58), 0),
                new CollageSlot(new Rect(heroWidth + Gap, 0, rightWidth, halfHeight), 1),
                new CollageSlot(new Rect(heroWidth + Gap, halfHeight + Gap, smallWidth, halfHeight), 2),
                new CollageSlot(new Rect(heroWidth + Gap + smallWidth + Gap, halfHeight + Gap, smallWidth, halfHeight), 3),
                new CollageSlot(new Rect(0, size.Height * 0.58, heroWidth, size.Height * 0.42), 4)
            ];
        }

        var heroHeight = size.Height * 0.54;
        var lowerHeight = size.Height - heroHeight - Gap;
        var topSideWidth = (size.Width - Gap) / 2;
        var lowerWidth = (size.Width - Gap * 2) / 3;
        return
        [
            new CollageSlot(new Rect(0, 0, topSideWidth, heroHeight), 0),
            new CollageSlot(new Rect(topSideWidth + Gap, size.Height * 0.04, topSideWidth, heroHeight * 0.92), 1),
            new CollageSlot(new Rect(0, heroHeight + Gap, lowerWidth, lowerHeight), 2),
            new CollageSlot(new Rect(lowerWidth + Gap, heroHeight + Gap, lowerWidth, lowerHeight), 3),
            new CollageSlot(new Rect((lowerWidth + Gap) * 2, heroHeight + Gap, lowerWidth, lowerHeight), 4)
        ];
    }

    private static IReadOnlyList<CollageSlot> Six(Size size, int variant)
    {
        if (variant % 2 == 0)
        {
            var topHeight = size.Height * 0.54;
            var topWidth = (size.Width - Gap) / 2;
            var bottomWidth = (size.Width - Gap * 3) / 4;
            return
            [
                new CollageSlot(new Rect(0, 0, topWidth, topHeight), 0),
                new CollageSlot(new Rect(topWidth + Gap, 0, topWidth, topHeight), 1),
                new CollageSlot(new Rect(0, topHeight + Gap, bottomWidth, size.Height - topHeight - Gap), 2),
                new CollageSlot(new Rect(bottomWidth + Gap, topHeight + Gap, bottomWidth, size.Height - topHeight - Gap), 3),
                new CollageSlot(new Rect((bottomWidth + Gap) * 2, topHeight + Gap, bottomWidth, size.Height - topHeight - Gap), 4),
                new CollageSlot(new Rect((bottomWidth + Gap) * 3, topHeight + Gap, bottomWidth, size.Height - topHeight - Gap), 5)
            ];
        }

        var leftWidth = size.Width * 0.36;
        var rightWidth = size.Width - leftWidth - Gap;
        var rightTopHeight = size.Height * 0.52;
        var rightTopWidth = (rightWidth - Gap) / 2;
        var rightBottomWidth = (rightWidth - Gap * 2) / 3;
        return
        [
            new CollageSlot(new Rect(0, 0, leftWidth, size.Height), 0),
            new CollageSlot(new Rect(leftWidth + Gap, 0, rightTopWidth, rightTopHeight), 1),
            new CollageSlot(new Rect(leftWidth + Gap + rightTopWidth + Gap, 0, rightTopWidth, rightTopHeight), 2),
            new CollageSlot(new Rect(leftWidth + Gap, rightTopHeight + Gap, rightBottomWidth, size.Height - rightTopHeight - Gap), 3),
            new CollageSlot(new Rect(leftWidth + Gap + rightBottomWidth + Gap, rightTopHeight + Gap, rightBottomWidth, size.Height - rightTopHeight - Gap), 4),
            new CollageSlot(new Rect(leftWidth + Gap + (rightBottomWidth + Gap) * 2, rightTopHeight + Gap, rightBottomWidth, size.Height - rightTopHeight - Gap), 5)
        ];
    }

    private static IReadOnlyList<CollageSlot> AssignAssetsToMatchingSlots(
        IReadOnlyList<CollageSlot> slots,
        IReadOnlyList<ImageAsset> assets)
    {
        if (slots.Count <= 1)
        {
            return slots;
        }

        var available = assets
            .Select((asset, index) => new AssetMatch(index, asset.AspectRatio, asset.PixelWidth * asset.PixelHeight))
            .ToList();

        var orderedSlots = slots
            .Select((slot, slotIndex) => new
            {
                Slot = slot,
                SlotIndex = slotIndex,
                Aspect = slot.Bounds.Height <= 0 ? 1 : slot.Bounds.Width / slot.Bounds.Height,
                Area = slot.Bounds.Width * slot.Bounds.Height
            })
            .OrderByDescending(item => item.Area)
            .ToList();

        var result = new CollageSlot[slots.Count];
        foreach (var slot in orderedSlots)
        {
            var best = available
                .OrderBy(asset => Math.Abs(Math.Log(Math.Max(0.01, asset.AspectRatio) / Math.Max(0.01, slot.Aspect))))
                .ThenByDescending(asset => slot.Area)
                .First();

            result[slot.SlotIndex] = slot.Slot with { AssetIndex = best.Index };
            available.Remove(best);
        }

        return result;
    }

}

public readonly record struct CollageSlot(Rect Bounds, int AssetIndex);

file readonly record struct AssetMatch(int Index, double AspectRatio, int Pixels);
