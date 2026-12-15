using System.Collections.Generic;
using UnityEngine;

public class Workbench : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private float interactRange = 2.2f;
    [SerializeField] private GameObject interactPrompt;

    [Header("Workbench Tier Settings")]
    [SerializeField] private string workbenchTitle = "작업대 제작";
    [SerializeField] private List<CraftingRecipe> recipes = new List<CraftingRecipe>();

    private Transform player;

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private void Update()
    {
        if (player == null || CraftingUI.Instance == null) return;
        if (ChestUI.Instance != null && ChestUI.Instance.IsOpen) return;

        float dist = Vector2.Distance(transform.position, player.position);
        bool inRange = dist <= interactRange;

        if (interactPrompt != null)
        {
            interactPrompt.SetActive(inRange && !CraftingUI.Instance.IsOpen);
        }

        if (inRange && Input.GetKeyDown(KeyCode.E))
        {
            CraftingUI.Instance.ToggleWorkbench(workbenchTitle, recipes, this);
        }
        else if (!inRange && CraftingUI.Instance.IsOpen && CraftingUI.Instance.CurrentWorkbench == this)
        {
            CraftingUI.Instance.Close();
        }
    }
}