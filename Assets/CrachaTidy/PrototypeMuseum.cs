using CrachaTidy;
using UnityEngine;

public sealed class PrototypeMuseum : MonoBehaviour
{
    public const int FirstBadgeId = -1;
    public const int CorrectDesk = 5;
    [SerializeField] private Transform displaySpot;
    [SerializeField] private SpriteRenderer foundingPhoto;
    private PrototypeBadge exhibit;
    public bool Solved { get; private set; }
    internal PrototypeBadge Exhibit => exhibit;
    internal void RestoreSolved(bool solved) => Solved = solved;

    public void Initialize(PrototypeArchive archive)
    {
        exhibit = archive.SpawnBadge(FirstBadgeId, null, displaySpot.position);
        foundingPhoto.sprite = PortraitArt.Create(BadgeRoster.CeoPortrait);
    }

    private void OnDestroy()
    {
        if (foundingPhoto == null || foundingPhoto.sprite == null)
            return;
        Destroy(foundingPhoto.sprite.texture);
        Destroy(foundingPhoto.sprite);
    }

    public string TryMatch(int desk, PrototypeBadge held)
    {
        if (Solved)
            return "Museum complete. The brass frame is already yours.";
        if (held == null || held != exhibit)
            return "Bring the museum’s first lost badge to this desk.";
        if (desk != CorrectDesk)
            return "That desk does not match. Check the staff photo and founding memo.";
        Solved = true;
        return "Match found! Helena started at this return desk. Brass badge frame unlocked.";
    }

    public void ShowRestoredBadge()
    {
        exhibit.transform.SetParent(null, true);
        exhibit.transform.SetPositionAndRotation(displaySpot.position, Quaternion.Euler(90, 0, 0));
    }
}
