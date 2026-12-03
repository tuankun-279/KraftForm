using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// The level map screen (#levels) in the UI prefab: back button, title, the map viewport and the Replay / Next
    /// buttons. Region strips, trail dots and level nodes are pooled prefab items under <see cref="Content"/>; the crane
    /// is one item drawn on top. Layout lives in the prefab; <see cref="MapController"/> only places and fills items.
    /// </summary>
    public sealed class MapView : UIScreen
    {
        public Button Back;
        public TMP_Text Title;
        [Tooltip("The masked map area; taps and drags on it scroll the map and pick nodes.")]
        public RectTransform Viewport;
        public RectTransform Content;
        public MapNodeItem NodePrefab;
        public Image DotPrefab;
        [Header("Map art (generated, Art/UI/Map and Art/Map)")]
        [Tooltip("The ground mesh, tinted per region kind.")]
        public MapGround Ground;
        [Tooltip("The road along the level trail.")]
        public MapRibbon Road;
        [Tooltip("One ribbon per river or stream, made from this prefab under WaterLayer.")]
        public MapRibbon WaterPrefab;
        [Tooltip("Layers in drawing order; pooled sprites are made under them from SpritePrefab.")]
        public RectTransform PatchLayer, PaddyLayer, FenceLayer, FlowerLayer, WaterLayer, PondLayer, ReedLayer, PlankLayer, DotLayer, ObjectLayer, SmokeLayer, DrifterLayer, RibbonLayer, NodeLayer, PuffLayer;
        [Tooltip("A plain raycast-free Image, pivot at the bottom centre: every scenery sprite is one of these.")]
        public Image SpritePrefab;
        [Tooltip("The batch ribbon between batches (paper ribbon and its label).")]
        public MapBatchRibbon RibbonPrefab;
        [Tooltip("Every map sprite, looked up by name (map_tree, map_house, ...).")]
        public Sprite[] Sprites;
        public Sprite NodeDone, NodeNext, NodeLocked, FlagOpen, FlagDone;
        public RectTransform Crane;
        public RectTransform CraneShadow;
        [Tooltip("The crane's image and its two wing poses (generated art): wings up while the flap is high.")]
        public Image CraneArt;
        public Sprite CraneUp, CraneDown;
        public RectTransform CloudBand;
        public TMP_Text CloudNote;
        public Button CloudButton;
        public LabeledButton Replay, Next;
        [Tooltip("The accent layer of each map button (.mapbtn::before), shown when the button is 'hot'.")]
        public CanvasGroup ReplayHot, NextHot;
    }
}
