using UnityEngine;

// Plays the AudioSource clip with a random pitch when the object appears (e.g. on the death puff)
[RequireComponent(typeof(AudioSource))]
public class RandomPitch : MonoBehaviour
{
    [Tooltip("How much the pitch can go up or down. 0.1 = between 0.9 and 1.1.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float pitchVariation = 0.15f;

    private void Awake()
    {
        AudioSource source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.Play();
    }
}