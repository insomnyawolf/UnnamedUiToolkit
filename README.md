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
| ``[Group("...")]`` | Puts this member and the ones after it in a box, until the next ``[Group]``. Not drawn while everything in it is hidden. Can have a ``Tooltip`` and an ``Accent`` color. With ``IsFoldable = true`` it can be opened, and starts closed. Inherit from it to reuse a group |
| ``[Percentage(0.5f, 2)]`` | A slider like ``[Range]`` that shows 1 as 100%. Only for ``float`` and ``double`` |
| ``[Options(nameof(Member))]`` | A dropdown with the values that another member gives |
| ``[SearchableOptions(nameof(Member))]`` | Like ``[Options]``, but with a search field, for long lists |
| ``[Message("...")]`` | A box with a text above the member, or on top of a class. Can be a warning or an error. Inherit from it to reuse a message |
| ``[LiveMessage(nameof(Member))]`` | Like ``[Message]``, but another member gives the text |
| ``[Banner("...")]`` | On a class: a band with a title on top of the inspector, above its other attributes |
| ``[Description("...")]`` | A small text below the member |
| ``[Button]`` | A button that runs a method without parameters |
| ``[OnChange(nameof(Method))]`` | After the user, a button or another callback changes it |
| ``[OnChangeDelayed(nameof(Method))]`` | Like ``[OnChange]``, but text and number fields wait for enter or losing focus |
| ``[OnExternalChange(nameof(Method))]`` | After undo, redo or a script changes it |
| ``[OnHierarchyChange]`` | On a method: the GameObject or any of its parents changed |

Everything in this list works the same on serialized members and on the rest, except ``[DefaultSerializer]``.
Unity's own attributes (``[Range]``, ``[Delayed]``...) and property drawers only work on serialized fields.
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

## Dropdowns

``[Options]`` and ``[SearchableOptions]`` work on ``string``, ``int``, ``float`` and Unity objects. The other member has a list or an array of the same type:

```cs
[SearchableOptions(nameof(FindShapes))]
public string Shape;

private List<string> FindShapes() => ...
```

A value that isn't in the list is kept, and has "(missing)" next to it.
With several objects selected, only the values that all of them have can be chosen.
The list is read all the time while the inspector is open, so it has to be fast.

To open the same search from your own drawer, use a ``SearchPopup``. Its options can also have a text at the right and be suggested, which gives them another color:

```cs
var options = meshes.Select(mesh => new SearchOption(mesh.name, mesh.transform.parent.name, isSuggested: mesh == body)).ToList();

new SearchPopup(options, index => Use(meshes[index])).Show(button);
```

## Messages

``[LiveMessage]`` reads a field, a property or a method without parameters of the same class, and keeps the message up to date:

```cs
[LiveMessage(nameof(CheckSpeed), MessageLevel.Warning)]
public float Speed;

private string CheckSpeed() => Speed > 100 ? "That is too fast." : null;
```

Nothing is shown while it is null or empty. Return an ``InspectorMessage`` to choose the level in the code, or several of them to show more than one.
It is called all the time while the inspector is open, so it has to be fast.

If the texts come from editor code, add a ``MessageList`` in your own drawer and call its ``Show``.

## Banners

```cs
[Banner("My tool", Description = "What it does", Tag = "My package", Icon = "Assets/Icon.png", Background = "#505051", Accent = "#FF5947")]
public class MyTool : MonoBehaviour { }
```

Everything except the title is optional. ``Tag`` is a small text at the right, to tell which package it belongs to.
``TitleColor`` and ``DescriptionColor`` change the texts.
To use the same style in several places, inherit from it and set the colors in the constructor:

```cs
public class MyBannerAttribute : BannerAttribute
{
    public MyBannerAttribute(string title) : base(title) => Accent = "#FF5947";
}
```

For a different design, give it a drawer in an editor assembly. It can return any element, for example one made with UI Builder.
It can also start from the normal one, whose parts are called ``icon``, ``texts``, ``title``, ``description`` and ``tag``:

```cs
public class MyBannerDrawer : BannerDrawer<MyBannerAttribute>
{
    protected override VisualElement Create(MyBannerAttribute banner, DrawContext context)
    {
        var normal = base.Create(banner, context);

        normal.Q("title").style.fontSize = 24;

        return normal;
    }
}
```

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

## Adding UI to a class

To add something above or below all the members of a class, write a ``TypeDrawer`` for it in an editor assembly. The class doesn't need an attribute for it, only ``[UnnamedUiToolkit]``:

```cs
public class MyToolDrawer : TypeDrawer<MyTool>
{
    public override VisualElement After(MyTool tool, DrawContext context) => new Button(tool.Run) { text = "Run" };
}
```

It also works on nested classes, and on the classes that inherit from it.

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
- Validation
- Buttons next to each other. For now each one has its own row
- Refusing values without exceptions. For now a callback has to throw a ``CallbackException``
- Theming: choose the colors in one place, for example of messages and groups. For now they are written in the code
- Attributes inside list elements. For now ``[OnChange]``, ``[ShowIf]``, ``[Button]`` and the others are ignored there
- ``[Options]`` and ``[SearchableOptions]`` on enums, without having to give the values. Not for ``[Flags]``, those need a menu where several can be chosen
- Undo for runtime values. For now only what Unity saves can be undone, also when a runtime property changes it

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
