using System.Collections.Generic;

public interface IInputHintSource
{
    void CollectHints(List<InputHint> hints);
}
