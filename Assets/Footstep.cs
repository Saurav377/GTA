using UnityEngine;

public class Footstep : MonoBehaviour
{
    AudioSource footstep;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        footstep = GetComponent<AudioSource>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter(Collider collision)
    {
        if (collision.gameObject.tag != "Player")
        {
            footstep.Play();
        }
    }


}
