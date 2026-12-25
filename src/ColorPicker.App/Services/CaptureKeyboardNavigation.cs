namespace ColorPicker.App.Services;

internal static class CaptureKeyboardNavigation
{
    public const int FineStep = 1;
    public const int CoarseStep = 10;
    public const int MouseReleaseThreshold = 12;

    public static int ResolveStep(bool coarse) => coarse ? CoarseStep : FineStep;

    public static void Move(
        int currentX,
        int currentY,
        int deltaX,
        int deltaY,
        int width,
        int height,
        out int nextX,
        out int nextY)
    {
        if (width <= 0 || height <= 0)
        {
            nextX = currentX;
            nextY = currentY;
            return;
        }

        nextX = Math.Clamp(currentX + deltaX, 0, width - 1);
        nextY = Math.Clamp(currentY + deltaY, 0, height - 1);
    }

    public static bool ShouldReleaseMouseLock(
        int cursorX,
        int cursorY,
        int lockedCursorX,
        int lockedCursorY) =>
        Math.Abs(cursorX - lockedCursorX) > MouseReleaseThreshold ||
        Math.Abs(cursorY - lockedCursorY) > MouseReleaseThreshold;
}