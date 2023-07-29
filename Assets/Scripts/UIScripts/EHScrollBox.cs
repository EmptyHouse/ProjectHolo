using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EHScrollBox<T> : MonoBehaviour where T : MonoBehaviour
{
    [SerializeField]
    private ScrollRect AssociatedScrollRect;
    [SerializeField]
    private VerticalLayoutGroup ContentTransform;
    private List<T> Items = new List<T>();

    public T AddItem(T ItemPrefab)
    {
        T NewItem = Instantiate(ItemPrefab);
        Items.Add(NewItem);
        return NewItem;
    }

    public void HideAllItems()
    {
        foreach (T Item in Items)
        {
            Item.gameObject.SetActive(false);
        }
    }

    public T GetItemAtIndex(int Index)
    {
        if (Index < 0 || Index >= Items.Count)
        {
            return null;
        }
        
        return Items[Index];
    }

    public void ScrollToItem(T Item)
    {
        var objPosition = (Vector2)AssociatedScrollRect.transform.InverseTransformPoint(Item.transform.position);
        var scrollHeight = AssociatedScrollRect.GetComponent<RectTransform>().rect.height;
        var objHeight = Item.GetComponent<RectTransform>().rect.height;

        if (objPosition.y > scrollHeight / 2)
        {
            ContentTransform.transform.localPosition = new Vector2(ContentTransform.transform.localPosition.x,
                ContentTransform.transform.localPosition.y - objHeight - ContentTransform.padding.top);
        }

        if (objPosition.y < -scrollHeight / 2)
        {
            ContentTransform.transform.localPosition = new Vector2(ContentTransform.transform.localPosition.x,
                ContentTransform.transform.localPosition.y + objHeight + ContentTransform.padding.bottom);
        }

    }
}
