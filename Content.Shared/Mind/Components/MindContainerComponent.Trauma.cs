namespace Content.Shared.Mind.Components;

public sealed partial class MindContainerComponent
{
    /// <summary>
    /// True if we had mind at some point, false otherwise.
    /// </summary>
    [DataField, AutoNetworkedField]
    [Access(Other = AccessPermissions.ReadWriteExecute)]
    public bool HadMind;
}
