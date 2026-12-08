using UnityEngine;

namespace StuMillman.Toolkit.Interaction
{
    /// <summary>Gives the Interactor an item, then disappears. Can also be collected by walking into its trigger.</summary>
    [AddComponentMenu("Toolkit/Interaction/Pickup")]
    public class Pickup : Interactable
    {
        [Header("Pickup")]
        [Tooltip("Item id added to the Interactor's inventory, e.g. \"KeyCard\" or \"Coin\".")]
        public string itemId = "Item";

        [Tooltip("Name shown to the player. Defaults to the item id.")]
        public string displayName;

        [Min(1)] public int amount = 1;

        [Tooltip("Collect on touching a trigger collider on this object (no button press).")]
        public bool autoPickup;

        [Tooltip("Destroy the object when collected (otherwise it's deactivated).")]
        public bool destroyOnPickup = true;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? itemId : displayName;

        public override string PromptText => amount > 1 ? $"{prompt} {DisplayName} x{amount}" : $"{prompt} {DisplayName}";

        protected override bool OnInteract(Interactor interactor)
        {
            interactor.AddItem(itemId, amount);
            if (destroyOnPickup) Destroy(gameObject);
            else gameObject.SetActive(false);
            return true;
        }

        /// <summary>{item} = display name, {amount} = amount, {name} = object name.</summary>
        protected override string FormatToast(string text) =>
            base.FormatToast(text).Replace("{item}", DisplayName).Replace("{amount}", amount.ToString());

        void OnTriggerEnter(Collider other)
        {
            if (!autoPickup) return;
            var interactor = other.GetComponentInParent<Interactor>();
            if (interactor != null) Interact(interactor);
        }

        protected override void Reset()
        {
            prompt = "Pick up";
            toast = "Picked up {item}";
        }
    }
}
