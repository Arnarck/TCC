using UnityEngine;

public class tutorialMainMenu : MonoBehaviour
{
    public GameObject[] tutorial_page;

    public int current_page = 0;

 public GameObject tutorial_menu;

    // public GameObject pause_ui;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

       public void show_tutorial_menu()
    {
      //  GI.player_card_game.pause_game();

       // pause_ui.SetActive(true);
        tutorial_menu.SetActive(true);
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

    public void hide_tutorial_menu()
    {
      //  GI.player_card_game.unpause_game();

        //pause_ui.SetActive(false);
        tutorial_menu.SetActive(false);
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

    public void next_tutorial_page()
    {
        tutorial_page[current_page].SetActive(false);
        tutorial_page[current_page + 1].SetActive(true);
        current_page++;
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

    public void previous_tutorial_page()
    {
        tutorial_page[current_page].SetActive(false);
        tutorial_page[current_page - 1].SetActive(true);
        current_page--;
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

}
