namespace RaylibHaloClone;

public sealed partial class Level
{
    private void AddLevelObject(ILevelObject levelObject)
    {
        levelObjects.Add(levelObject);
        if (levelObject is ISolidLevelObject solidObject) solidObjects.Add(solidObject);
        if (levelObject is IInteractable interactable) interactables.Add(interactable);
    }

    private void AddLevelObjects(IEnumerable<ILevelObject> objects)
    {
        foreach (ILevelObject levelObject in objects) AddLevelObject(levelObject);
    }

    private void RemoveLevelObject(ILevelObject levelObject)
    {
        levelObjects.Remove(levelObject);
        if (levelObject is ISolidLevelObject solidObject) solidObjects.Remove(solidObject);
        if (levelObject is IInteractable interactable) interactables.Remove(interactable);
    }

    private void AddDoor(Door door)
    {
        doors.Add(door);
        AddLevelObject(door);
    }

    private void AddSwitch(InteractableSwitch interactableSwitch)
    {
        switches.Add(interactableSwitch);
        AddLevelObject(interactableSwitch);
    }
}
