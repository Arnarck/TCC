using UnityEngine;

public class Cheats : MonoBehaviour
{
    public GameObject cheats_panel;

    public void toggle_cheats_panel()
    {
        if (cheats_panel.activeInHierarchy)
        {
            cheats_panel.SetActive(false);
        }
        else
        {
            cheats_panel.SetActive(true);
        }
    }

    public void win()
    {
        GI.player_card_game.win();
    }

    public void lose()
    {
        GI.player_card_game.lose();
    }

    public void kill_boss()
    {
        if (!GI.card_system.is_player_turn)
        {
            GI.card_system.update_turn();
        }

        GI.boss.remove_all_cards_from_desk();
        GI.boss.gameObject.SetActive(false);

        GI.card_system.spawn_next_boss();
    }

    // Used in UI/HUD
    public void play_button_click()
    {
        GI.audio_player.play(Audio_Type.BUTTON_CLICK);
    }
}
