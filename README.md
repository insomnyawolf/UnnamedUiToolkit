# UnnamedUiToolkit

A simple tool to create advanced Unity inspectors in a declarative way: annotate your classes and react to what changes.

Originally built as part of ``insomnyawolf.ndmf-tools``

Needs Unity 2022.3 or newer.

## Usage

Annotate the component or ScriptableObject with ``[UnnamedUiToolkit]``, then its members, also inside nested classes and structs.

If your scripts are in an assembly definition, reference ``insomnyawolf.unnamed-ui-toolkit.runtime``.

```cs
[UnnamedUiToolkit]
public class Example : MonoBehaviour
{
    [OnChange(nameof(SpeedChanged))]
    public float Speed;

    [ReadOnly]
    public float Doubled;

    [Show]
    public int NotSerialized { get; set; }

    private void SpeedChanged(float oldValue, float newValue) => Doubled = newValue * 2;

    [Button]
    private void Stop() => Speed = 0;

    [OnHierarchyChange]
    private void Moved(HierarchyChange change) => Debug.Log($"{change.Kind} on {change.Changed}");
}
```

Everything that Unity serializes is shown. Anything else is shown when it has any of these attributes, so ``[Show]`` is only needed when there is no other one.

| Attribute | What it does |
|---|---|
| ``[Show]`` | Shows a member that isn't serialized and has no other attribute of this list. Its value is lost on domain reload |
| ``[Hide]`` | Not drawn, but its events still work. The same as ``[ShowIf(false)]`` |
| ``[Skip]`` | Ignored completely |
| ``[ReadOnly]`` | Visible, only editable from code |
| ``[ShowIf(nameof(Member))]`` | Only visible while the other member is true |
| ``[EnableIf(nameof(Member))]`` | Only editable while the other member is true |
| ``[DisplayName("...")]`` | Changes the label |
| ``[Order(n)]`` | Lower first, the default is 0 |
| ``[Inline]`` | Shows the members of a nested object without a foldout or a label |
| ``[DefaultSerializer]`` | Uses Unity's drawer for the whole value |
| ``[Title("...")]`` | Like ``[Header]``, but also for buttons and classes |
| ``[Group("...")]`` | Puts this member and the ones after it in a box, until the next ``[Group]``. Can have a ``Tooltip`` and an ``Accent`` color. Inherit from it to reuse a group |
| ``[Description("...")]`` | A small text below the member |
| ``[Button]`` | A button that runs a method without parameters |
| ``[OnChange(nameof(Method))]`` | After the user, a button or another callback changes it |
| ``[OnChangeDelayed(nameof(Method))]`` | Like ``[OnChange]``, but text and number fields wait for enter or losing focus |
| ``[OnExternalChange(nameof(Method))]`` | After undo, redo or a script changes it |
| ``[OnHierarchyChange]`` | On a method: the GameObject or any of its parents changed |

Unity's own attributes (``[Range]``, ``[Delayed]``...) and property drawers work on serialized fields.
``[Header]``, ``[Space]`` and ``[Tooltip]`` work on everything Unity lets you put them on. For ``[Tooltip]`` that includes buttons, but it is ignored on classes.
On Unity 2022 ``[Header]`` only works on fields. For a property use ``[Title]``, or ``[field: Header]`` if it is serialized.

## Conditions

``[ShowIf]`` and ``[EnableIf]`` depend on a field, a property or a method without parameters of the same class:

```cs
[ShowIf(nameof(UseCustomPath))]        // while it is true
[ShowIf(nameof(UseCustomPath), false)] // while it is false
[ShowIf(nameof(Shape), Shape.Circle)]  // while it has that value
```

They work on fields, properties, buttons and whole nested objects. A hidden member keeps its value and its events.
With several objects selected it is enough if one of them meets the condition.

## Custom attributes

Any attribute can have its own look. Create the attribute in your runtime assembly:

```cs
public class NoteAttribute : Attribute
{
    public string Text { get; }
    public NoteAttribute(string text) => Text = text;
}
```

And its drawer in an editor assembly that references ``insomnyawolf.unnamed-ui-toolkit``. There is nothing to register:

```cs
public class NoteDrawer : AttributeDrawer<NoteAttribute>
{
    public override VisualElement Before(NoteAttribute note, DrawContext context) => new Label(note.Text);
}
```

It works on classes, fields, properties and buttons. ``After`` adds something below and ``Modify`` changes what was created.
``DrawContext`` gives access to the inspected object and to the current value.

It only changes how things look: members that aren't serialized still need ``[Show]``.

## Event rules

- Callbacks can take nothing, ``(newValue)``, ``(oldValue, newValue)`` or ``(MemberChange)``
- They run after the value is applied, once per selected object
- If a callback changes other members, their ``[OnChange]`` runs too. A loop is stopped with a warning that shows its path
- If two members update each other, return early when they already match. Otherwise one can overwrite what the user wrote in the other
- A callback can correct its own member (for example clamp it) without causing a loop
- If a callback throws, its message floats next to the field for a few seconds. To refuse a value, set the old one back and throw with the reason
- ``throw new CallbackException("...", MessageLevel.Warning)`` chooses how serious it looks, there and in the console. The default and any other exception is an error
- An edit and everything its callbacks changed on that object is a single undo step. A refused edit that changed nothing leaves no step
- What ``[OnExternalChange]`` and ``[OnHierarchyChange]`` change doesn't add undo steps, that would delete the redo history
- ``[OnHierarchyChange]`` works on every loaded component in edit mode, selected or not. The other events only exist **while the inspector is open**
- Hierarchy events don't run in play mode, or for objects that were just loaded, created or duplicated
- A hierarchy callback isn't called again for what it does to its own hierarchy. If several keep triggering each other they are stopped with a warning
- Opening an inspector never changes the object

``HierarchyChange.Kind`` can be ``Parent``, ``SiblingOrder``, ``Children``, ``Components``, ``Name`` or ``Active``, or several at once.
``Changed`` is the closest object that changed.

## Known limits

- Attributes inside list and array elements are ignored, elements use Unity's drawer
- Changes made from a context menu (reset, delete array element, prefab revert) count as external
- Tools that embed the inspector through ``OnInspectorGUI`` get Unity's default one

## To do

- ``[SerializeReference]`` with a type picker. For now it uses Unity's drawer
- UI for any object in any window, not only inspectors
- Custom drawers for whole types that can use the toolkit inside: draw members with their attributes, and trigger ``[OnChange]`` and the other events. A ``PropertyDrawer`` works today, but the attributes inside the type are ignored
- Dropdowns and validation
- Refusing values and showing messages without exceptions. For now a callback has to throw a ``CallbackException``
- Theming: choose the colors in one place, for example of messages and groups. For now they are written in the code
- Attributes inside list elements. For now ``[OnChange]``, ``[ShowIf]``, ``[Button]`` and the others are ignored there

## Status

On development, accepting feature requests

## Where things are

| Folder | What is in it |
|---|---|
| ``Runtime/Attributes`` | The attributes, sorted by what they do: ``Appearance``, ``Events`` and ``Visibility`` |
| ``Runtime/Events`` | What the callbacks receive and throw |
| ``Editor/Model`` | Reads the attributes of a class, and how to get and set its members |
| ``Editor/View`` | Creates the inspector from the model |
| ``Editor/Drawers`` | How each attribute looks. ``AttributeDrawer<T>`` is the base of all of them, also of yours |
| ``Editor/Events`` | Notices the changes and runs the callbacks |

## Tests

They are in ``Tests~``, which Unity ignores. Import them from the Samples tab of the Package Manager to run them, but edit the ones in ``Tests~``.
