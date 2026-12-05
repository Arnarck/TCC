using UnityEngine;


public enum Audio_Type
{
    // Gameplay
    COLLECT_CARD_FROM_DESK,
    ACTIVATE_PLAYER_CARD_ABILITY,
    SWITCH_TURN,
    ACTIVATE_BOSS_CARD_ABILITY,
    MAKE_TRIO,
    DELETE_PLAYER_CARD,
    SELECT_CARD_IN_HAND,
    START_MEMORIZATION_PHASE,
    THREE_CARDS_SELECTED,
    PLAYER_WIN,
    PLAYER_LOSE,
    BOSS_INTRO,
    BOSS_TAKE_DAMAGE,
    PLAYER_TAKE_DAMAGE,
    BOSS_PHASE_2,

    // UI
    BUTTON_CLICK,
    SWITCH_MENU,

    // Ambient
    AMBIENT_SOUND_1,
    AMBIENT_SOUND_2,

    // Music
    GAMEPLAY_MUSIC,
    MAIN_MENU_MUSIC,

    COUNT,
}


public class AudioPlayer : MonoBehaviour
{
    public AudioSource[] audios;
    private float[] base_volumes;

    void Awake()
    {
        GI.audio_player = this;

        // Salva os volumes originais configurados no Inspector
        base_volumes = new float[audios.Length];
        for (int i = 0; i < audios.Length; i++)
        {
            if (audios[i] != null)
            {
                base_volumes[i] = audios[i].volume;
            }
        }

        // Creates data
        if (!PlayerPrefs.HasKey("master_volume"))
        {
            PlayerPrefs.SetFloat("master_volume", 1f);
            PlayerPrefs.SetFloat("sfx_volume", 1f);
            PlayerPrefs.SetFloat("music_volume", 1f);
        }

        update_volumes();
    }

    private void Start()
    {
        play(Audio_Type.AMBIENT_SOUND_1);
        play(Audio_Type.AMBIENT_SOUND_2);

        if (GI.player_card_game)
        {
            play(Audio_Type.GAMEPLAY_MUSIC);
        }
        else
        {
            play(Audio_Type.MAIN_MENU_MUSIC);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void update_volumes()
    {
        float master_volume = PlayerPrefs.GetFloat("master_volume", 1f);
        float sfx_volume    = PlayerPrefs.GetFloat("sfx_volume", 1f);
        float music_volume  = PlayerPrefs.GetFloat("music_volume", 1f);

        // Update all audio volumes
        for (int i = 0; i < audios.Length; i++)
        {
            if (audios[i] == null) continue;

            if (i == (int)Audio_Type.GAMEPLAY_MUSIC || i == (int)Audio_Type.MAIN_MENU_MUSIC)
            {
                // Music
                audios[i].volume = base_volumes[i] * master_volume * music_volume;
            }
            else
            {
                // SFX
                audios[i].volume = base_volumes[i] * master_volume * sfx_volume;
            }
        }
    }

    public void play(Audio_Type type)
    {
        audios[(int)type].Play();
        Debug.Log("Playing: " + type);
    }
}

