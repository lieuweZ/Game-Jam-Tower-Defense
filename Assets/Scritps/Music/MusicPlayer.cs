using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
	private AudioSource _musicSource;
	[SerializeField] private AudioClip musicClip;

	private void Awake()
	{
		_musicSource = GetComponent<AudioSource>();

		_musicSource.loop = true;
        _musicSource.clip = musicClip;

        if (!_musicSource.isPlaying)
			_musicSource.Play();

		DontDestroyOnLoad(gameObject);
	}
}
