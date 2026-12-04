using System.Collections.Generic;

public class StoragePlacementService : IInputHintSource
{
    public bool HasPreview { get; set; }
    public bool CanPlace { get; set; }

    public void CollectHints(List<InputHint> hints)
    {
        if (!HasPreview)
            return;

        if (CanPlace)
            hints.Add(new InputHint("Interact", "hint.place", true));

        hints.Add(new InputHint("Rotate", "hint.rotate", true));
    }
}
