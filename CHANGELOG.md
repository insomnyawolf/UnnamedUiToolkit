# Changelog => insomnyawolf.UnnamedUiToolkit

Still Wip

## 0.2

- New: ``[Percentage]``, a slider that shows 1 as 100%, for ``float`` and ``double``
- New: ``[Message]`` and ``[LiveMessage]``, boxes with a text that is fixed or comes from your code
- New: ``MessageList``, to show messages from your own drawers
- New: ``[Options]`` and ``[SearchableOptions]``, dropdowns with the values that your code gives
- New: ``SearchPopup``, a list with a search field for your own drawers
- New: ``TypeDrawer<T>``, to add UI to a class without an attribute
- New: ``[Group]`` can be foldable
- Groups aren't drawn while everything in them is hidden
- New: ``[Banner]``, a title on top of the inspector, and ``BannerDrawer<T>`` to design your own

## 0.1

Rewritten on UI Toolkit, needs Unity 2022.3 or newer

- Unity owns the serialized data, so edits, events and buttons inside nested classes and structs work
- Lists, structs, property drawers, multi editing and prefabs work
- Callbacks can receive the values and trigger other callbacks, loops are stopped with a warning
- New: ``[Show]``, ``[OnChangeDelayed]``, ``[Order]``, ``[OnExternalChange]``, ``[OnHierarchyChange]``
- New: ``[ShowIf]`` and ``[EnableIf]``. ``[Hide]`` is now a short name for ``[ShowIf(false)]``
- New: ``[Inline]`` for nested objects without a foldout
- New: ``[Group]`` and ``[Description]``
- New: ``AttributeDrawer<T>`` to give your own attributes a look, and ``[Title]``
- ``[Header]``, ``[Space]`` and ``[Tooltip]`` also work on members that Unity doesn't serialize
- ``[Hide]`` and ``[ReadOnly]`` do something now
- Members that aren't serialized need ``[Show]`` or another attribute to appear
- Removed ``[RuntimeOnly]`` and ``DefaultSerializer.IncludeChildren``
- The test component is now a sample, Newtonsoft isn't needed anymore
- The attributes are sorted in folders and the big classes are split. Nothing works differently
- What only the toolkit uses is internal now, for example ``TypeModel`` and ``ChangeTracker``

## 0.0.2

Nvm for now back to IMGUI untill i have the architecture properly figured out as it's simpler to deal with

Later i plan to rework it since most of the complex logic is generating the node tree with the specific metadata
The intention is to make it fully transparent to the user as it will keep being declarative and using attributes but you will be able to even use custom controls that you write woth them

## 0.0.1

Rewrite from scratch trying to fix a lot of the shortcomings and using ``UI Toolkit`` (that's where the name comes from)

## 0.0.0

Based on UnityImgui (i like IMGUI but unity makes it hell)

Almost working

But Dropped