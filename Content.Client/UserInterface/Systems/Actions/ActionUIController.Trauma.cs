using System.Linq;
using Content.Shared.Actions.Components;
using Content.Trauma.Common.Wizard;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controllers;

namespace Content.Client.UserInterface.Systems.Actions;

public sealed partial class ActionUIController : IOnSystemChanged<CommonActionSpellSystem>
{
    [Dependency] private IEyeManager _eye = default!;

    [UISystemDependency] private readonly TransformSystem _transform = default!;
    [UISystemDependency] private readonly CommonActionSpellSystem? _spells = default;
    [UISystemDependency] private readonly EntityLookupSystem _lookup = default!;

    private List<EntityUid?> _actions = new();
    private readonly Dictionary<EntityUid, List<EntityUid?>> _savedActions = new();

    private void OnActionsSaved(EntityUid entity)
    {
        if (entity == default)
            return;

        if (_actions.Count == 0)
            return;

        _savedActions[entity] = new(_actions);
    }

    private void OnActionsLoaded(EntityUid entity)
    {
        if (entity == default)
        {
            _savedActions.Remove(entity);
            return;
        }

        if (_playerManager.LocalEntity == null)
            return;
        var localEntity = _playerManager.LocalEntity.Value;

        if (!_savedActions.TryGetValue(entity, out var savedActions))
            return;
        if (savedActions.Count == 0 || _actions.Count == 0 || _actions.SequenceEqual(savedActions))
            return;
        var metaQuery = EntityManager.GetEntityQuery<MetaDataComponent>();
        var actionQuery = EntityManager.GetEntityQuery<ActionComponent>();

        (EntityUid?, Type)? GetActionContainerAndType(EntityUid action)
        {
            if (actionQuery.TryComp(action, out var actionComp))
                return (actionComp.Container, typeof(ActionComponent));
            return null;
        }

        bool IdsEqual(EntityUid? a, EntityUid? b)
        {
            if (a == null && b == null)
                return true;
            if (a == null || b == null)
                return false;
            if (a.Value == b.Value)
                return true;
            if (entity == localEntity) // Action EntityUids are not equal but this is the same entity
                return false;
            if (!metaQuery.TryGetComponent(a.Value, out var metaA) ||
                !metaQuery.TryGetComponent(b.Value, out var metaB))
                return false;
            if (metaA.EntityPrototype?.ID != metaB.EntityPrototype?.ID)
                return false;

            var containerAndTypeA = GetActionContainerAndType(a.Value);
            var containerAndTypeB = GetActionContainerAndType(b.Value);

            if (containerAndTypeA == null || containerAndTypeB == null)
                return false;
            var (containerA, typeA) = containerAndTypeA.Value;
            var (containerB, typeB) = containerAndTypeB.Value;
            if (typeA != typeB)
                return false;
            if (containerA == containerB)
                return true;
            // Container for entity before ling polymorph is null for some reason
            return containerA == localEntity && containerB == null || containerA == null && containerB == localEntity;
        }

        List<EntityUid?> newActions = new();
        foreach (var savedAction in savedActions)
        {
            if (_actions.FirstOrDefault(x => IdsEqual(x, savedAction)) is { } action)
            {
                newActions.Add(action);
            }
        }
        var addedActions = _actions.Except(newActions);
        _actions = newActions.Concat(addedActions).ToList();
        OnActionsUpdated();
        _savedActions.Remove(entity);
    }

    public void OnSystemLoaded(CommonActionSpellSystem system)
    {
        system.StopTargeting += StopTargeting;
    }

    public void OnSystemUnloaded(CommonActionSpellSystem system)
    {
        system.StopTargeting -= StopTargeting;
    }
}
