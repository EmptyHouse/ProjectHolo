using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EHControllerIcon : MonoBehaviour
{
    [SerializeField] private float TimeToReachDestination = .3f;
    [SerializeField] private Image LeftArrow;
    [SerializeField] private Image RightArrow;
    [SerializeField] private TMP_Text ControllerNumberText;

    private Coroutine CurrentMoveRoutine = null;

    public void SetControllerNumber(int ControllerNumber)
    {
        ControllerNumberText.text = ControllerNumber.ToString();
    }

    public void SetSelectedPlayerNumber(int PlayerNum)
    {
        switch (PlayerNum)
        {
            case 1:
                LeftArrow.gameObject.SetActive(false);
                RightArrow.gameObject.SetActive(true);
                break;
            case 2:
                LeftArrow.gameObject.SetActive(true);
                RightArrow.gameObject.SetActive(false);
                break;
            default:
                LeftArrow.gameObject.SetActive(true);
                RightArrow.gameObject.SetActive(true);
                break;
        }
    }

    public void MoveToPosition(Vector2 Position)
    {
        if (CurrentMoveRoutine != null)
        {
            StopCoroutine(CurrentMoveRoutine);
        }

        CurrentMoveRoutine = StartCoroutine(MoveToPositionCoroutine(Position));
    }

    private IEnumerator MoveToPositionCoroutine(Vector2 Position)
    {
        RectTransform rectTransform = GetComponent<RectTransform>();
        Vector2 OriginalPosition = rectTransform.anchoredPosition;
        Vector2 Destination = Position;
        float TimeThatHasPassed = 0;

        while (TimeThatHasPassed < TimeToReachDestination)
        {
            yield return null;
            rectTransform.anchoredPosition =
                Vector2.Lerp(OriginalPosition, Destination, TimeThatHasPassed / TimeToReachDestination);
            TimeThatHasPassed += Time.deltaTime;
        }

        rectTransform.anchoredPosition = Destination;
        CurrentMoveRoutine = null;
    }
}
