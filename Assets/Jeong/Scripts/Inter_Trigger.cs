using UnityEngine;

public class Inter_Trigger : MonoBehaviour
{
    public GameObject interrogationUI;
    public Inter_Manager interrogationManager;

    private bool playerInside;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = true;
            interrogationUI.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            interrogationUI.SetActive(false);
        }
    }

    private void Update()
    {
        if (playerInside && Input.GetKeyDown(KeyCode.E))
        {
            interrogationUI.SetActive(false);

            interrogationManager.StartInterrogation();
        }
    }
}