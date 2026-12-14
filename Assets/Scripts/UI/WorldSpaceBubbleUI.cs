using TMPro;
using UnityEngine;
using ValetNgebut.Data;
using ValetNgebut.Entities;

namespace ValetNgebut.UI
{
    public class WorldSpaceBubbleUI : MonoBehaviour
    {
        [SerializeField] private GuestController guest;
        [SerializeField] private GameObject bubbleRoot;
        [SerializeField] private UnityEngine.UI.Image timerRingImage;
        [SerializeField] private UnityEngine.UI.Image iconBackgroundImage;
        [SerializeField] private TextMeshProUGUI modeLabelText;
        [SerializeField] private GameObject vipBadge;
        [SerializeField] private GameObject overflowWarningBadge;

        [Header("Icon Sprites")]
        [SerializeField] private UnityEngine.UI.Image modeIconImage;
        [SerializeField] private Sprite dropOffIcon;
        [SerializeField] private Sprite pickUpIcon;

        [Header("Timer Colors")]
        [SerializeField] private Color greenColor = new Color(0.25f, 0.88f, 0.35f);
        [SerializeField] private Color yellowColor = new Color(0.98f, 0.80f, 0.15f);
        [SerializeField] private Color redColor = new Color(0.95f, 0.25f, 0.22f);

        private void Awake()
        {
            if (guest == null) guest = GetComponentInParent<GuestController>();
        }

        private void OnEnable()
        {
            if (guest != null)
            {
                guest.OnWaitingStateChanged += HandleWaitingStateChanged;
                guest.OnPatienceUpdated += HandlePatienceUpdated;
            }
            if (bubbleRoot != null) bubbleRoot.SetActive(false);
        }

        private void OnDisable()
        {
            if (guest != null)
            {
                guest.OnWaitingStateChanged -= HandleWaitingStateChanged;
                guest.OnPatienceUpdated -= HandlePatienceUpdated;
            }
        }

        public void Configure(
            GuestController targetGuest,
            GameObject root,
            UnityEngine.UI.Image ring,
            UnityEngine.UI.Image iconBg,
            TextMeshProUGUI label,
            GameObject vip,
            GameObject overflow)
        {
            guest = targetGuest;
            bubbleRoot = root;
            timerRingImage = ring;
            iconBackgroundImage = iconBg;
            modeLabelText = label;
            vipBadge = vip;
            overflowWarningBadge = overflow;
        }

        public void ConfigureIcons(UnityEngine.UI.Image modeIcon, Sprite dropOffSprite, Sprite pickUpSprite)
        {
            modeIconImage = modeIcon;
            dropOffIcon = dropOffSprite;
            pickUpIcon = pickUpSprite;
        }

        private void HandleWaitingStateChanged(GuestMode mode, bool active)
        {
            if (bubbleRoot != null) bubbleRoot.SetActive(active);
            if (!active || guest == null) return;

            bool useIcon = modeIconImage != null && (mode == GuestMode.DropOff ? dropOffIcon != null : pickUpIcon != null);
            if (modeIconImage != null)
            {
                modeIconImage.gameObject.SetActive(useIcon);
                if (useIcon)
                {
                    modeIconImage.sprite = mode == GuestMode.DropOff ? dropOffIcon : pickUpIcon;
                    modeIconImage.color = mode == GuestMode.DropOff ? Color.white : guest.CarColor;
                }
            }

            if (modeLabelText != null)
            {
                modeLabelText.gameObject.SetActive(!useIcon);
                modeLabelText.text = mode == GuestMode.DropOff ? "KEY" : "CAR";
            }

            if (iconBackgroundImage != null)
            {
                Color bgCol = useIcon
                    ? (mode == GuestMode.DropOff ? new Color(0.15f, 0.20f, 0.28f, 1f) : new Color(0.95f, 0.92f, 0.85f, 1f))
                    : (mode == GuestMode.DropOff ? new Color(1f, 0.85f, 0.2f) : guest.CarColor);
                iconBackgroundImage.color = bgCol;

                if (modeLabelText != null && !useIcon)
                {
                    float lum = 0.299f * bgCol.r + 0.587f * bgCol.g + 0.114f * bgCol.b;
                    modeLabelText.color = lum > 0.52f ? Color.black : Color.white;
                }
            }

            if (vipBadge != null)
                vipBadge.SetActive(guest.GuestType == GuestType.VIP);

            HandlePatienceUpdated(guest.NormalizedPatience, guest.IsLobbyOverflowPenaltyActive);
        }

        private void HandlePatienceUpdated(float normalized, bool isOverflow)
        {
            if (timerRingImage != null)
            {
                timerRingImage.fillAmount = normalized;
                timerRingImage.color = normalized > 0.55f ? greenColor : (normalized > 0.25f ? yellowColor : redColor);
            }

            if (overflowWarningBadge != null)
                overflowWarningBadge.SetActive(isOverflow);
        }
    }
}
