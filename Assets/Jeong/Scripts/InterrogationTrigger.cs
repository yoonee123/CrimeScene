using UnityEngine;

public class InterrogationTrigger : MonoBehaviour
{
    public GameObject interrogationUI;
    public InterrogationManager interrogationManager;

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