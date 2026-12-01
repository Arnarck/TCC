using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class PlayerHUD : MonoBehaviour
{
    public TextMeshProUGUI boss_health_text;
    public TextMeshProUGUI player_health_text;
    public TextMeshProUGUI actions_remaining_text;
    public TextMeshProUGUI rounds_until_memorization_phase_text;
    public GameObject secret_interaction_panel;
    public GameObject memorization_phase_panel;
    public GameObject player_turn_message;
    public GameObject boss_turn_message;
    public GameObject pause_ui;
    public GameObject pause_menu;
    public GameObject win_menu;
    public GameObject lose_menu;
    public GameObject tutorial_menu;
    public GameObject[] tutorial_page;
    public int current_page = 0;
    public GameObject back_to_main_menu_panel;
    public GameObject card_game_hud;
    public GameObject trio_hud;
    public Sprite resumed_sprite;
    public Sprite paused_sprite;

    [Header("HISTORY PANEL")]
    public CanvasGroup history_panel_group;
    public GameObject text_box_prefab;
    public Transform text_box_panel;
    public Transform text_box_pool_parent;
    public GameObject text_prefab;
    public Transform text_pool_parent;
    public ScrollRect scroll_rect;
    public RectTransform scroll_view_content;
    public GameObject history_panel;
    public Transform history_panel_page_transform;
    public Transform history_panel_page_start_point;
    public Transform history_panel_page_end_point;

    [Header("TRIO")]
    public TextMeshProUGUI card_ability_description_text;
    public GameObject card_ability_description_panel;

    [Header("BOSS CARD PREVIEW HUD")]
    public GameObject boss_card_preview_hud;
    public GameObject boss_card_families_to_disable_group;
    public Image make_trio_image;
    public Transform trio_image_end_point;
    public float make_trio_animation_speed;
    public Button make_trio_button;
    public TextMeshProUGUI boss_card_keyword_description_text;
    public TextMeshProUGUI boss_card_disable_price_text;
    public Image[] boss_card_families_to_disable_image;

    [Header("CARD PREVIEW HUD")]
    public GameObject card_preview_hud;
    public GameObject ability_requirements_panel;
    public TextMeshProUGUI card_preview_keyword_description_text;
    public Image[] card_preview_ability_requirements_image;
    public Sprite[] families_sprite;
    [TextArea(3, 15)]public string[] keywords_description;

    [Header("FIRST PERSON")]
    public GameObject first_person_hud;
    public GameObject interaction_panel;
    public TextMeshProUGUI interaction_text;

    [Header("INTERNAL")]
    public bool update_scroll_view;
    public float memorization_phase_panel_t;
    public float trio_animation_t;
    public float show_memorization_phase_t;
    public float show_card_ability_description_t;
    public float hide_secret_interaction_message_t;
    public float history_panel_animation_t;
    public Vector3 trio_image_start_position;
    public Vector3 history_panel_page_start_position;
    public Vector3 history_panel_page_end_position;
    public List<TextMeshProUGUI> free_texts;
    public List<TextMeshProUGUI> living_texts;
    public List<TextBox> free_text_boxes;
    public List<TextBox> living_text_boxes;

    [Header("ANIMAÇÃO DAS FICHAS DE TURNO")]
    public float distanciaSubidaFicha = 500f;
    public float velocidadeFicha = 1400f;

    private RectTransform[] fichasTurno;
    private Vector2[] posicoesVisiveis;

    private int fichaAtual = -1;
    private int fichaDesejada = -1;

    private bool fichasPreparadas;

    private void Awake()
    {
        GI.player_hud = this;
    }

    private void Start()
    {
        trio_image_start_position = make_trio_image.transform.position;

        spawn_texts(50);
        spawn_text_boxes(50);
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (show_card_ability_description_t > 0f)
        {
            show_card_ability_description_t -= dt;
            if (show_card_ability_description_t <= 0f)
            {
                card_ability_description_panel.SetActive(false);
            }
        }

        if (trio_animation_t > 0f)
        {
            trio_animation_t -= dt*make_trio_animation_speed;
            if (trio_animation_t <= 0f)
            {
                trio_animation_t = 0f;
                make_trio_image.enabled = false;
                hide_trio_hud();
            }

            make_trio_image.transform.position = Vector3.Lerp(make_trio_image.transform.position, trio_image_end_point.position, 
                                                              1f - trio_animation_t);

            Color c = make_trio_image.color;
            c.a = trio_animation_t;
            make_trio_image.color = c;
        }

        if (memorization_phase_panel_t > 0f)
        {
            memorization_phase_panel_t -= dt;
            if (memorization_phase_panel_t <= 0f)
            {
                hide_memorization_phase_panel();
            }
        }

        if (show_memorization_phase_t > 0f)
        {
            show_memorization_phase_t -= dt;
            if (show_memorization_phase_t <= 0f)
            {
                show_memorization_phase_panel();
            }
        }

        if (hide_secret_interaction_message_t > 0f)
        {
            hide_secret_interaction_message_t -= dt;
            if (hide_secret_interaction_message_t <= 0f)
            {
                secret_interaction_panel.SetActive(false);
            }
        }

        if (history_panel_animation_t > 0f)
        {
            history_panel_animation_t -= dt*10f;
            if (history_panel_animation_t <= 0f)
            {
                history_panel_animation_t = 0f;
                history_panel.SetActive(!history_panel.activeInHierarchy);
            }

            history_panel_page_transform.position = Vector3.Lerp(history_panel_page_start_position, history_panel_page_end_position, 
                                                                 1f - history_panel_animation_t);
        }

        atualizar_animacao_turno();
    }

    private void LateUpdate()
    {
        if (update_scroll_view)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll_view_content);
            scroll_rect.verticalNormalizedPosition = 0f;

            update_scroll_view = false;
        }
    }

    public void update_rounds_until_memorization_phase()
    {
        rounds_until_memorization_phase_text.text = (3 - (GI.card_system.round_count % 3)).ToString();
    }

    public void show_memorization_phase_panel()
    {
        memorization_phase_panel.SetActive(true);
        memorization_phase_panel_t = 4f;
    }

    public void hide_memorization_phase_panel()
    {
        memorization_phase_panel.SetActive(false);
        memorization_phase_panel_t = 0f;
    }

    public void update_player_health_text()
    {
        player_health_text.text = GI.player_card_game.health.ToString();
    }

    public void update_boss_health_text()
    {
        boss_health_text.text = GI.boss.health.ToString();
    }

    public void update_actions_remaining_text()
    {
        actions_remaining_text.text = "Actions : " + GI.player_card_game.actions_remaining;
    }

    public void show_card_preview_hud(Card card)
    {
        card_preview_hud.SetActive(true);
        for (int i = 0; i < card.keywords.Length; i++)
        {
            if (i == 0)
            {
                card_preview_keyword_description_text.text = keywords_description[(int)card.keywords[i]];
            }
            else
            {
                card_preview_keyword_description_text.text += "\n\n" + keywords_description[(int)card.keywords[i]];
            }
        }

        if (card.families_in_trio_to_activate_ability.Length < 1)
        {
            ability_requirements_panel.SetActive(false);
        }
        else
        {
            ability_requirements_panel.SetActive(true);
            for (int i = 0; i < card_preview_ability_requirements_image.Length; i++)
            {
                if (i < card.families_in_trio_to_activate_ability.Length)
                {
                    card_preview_ability_requirements_image[i].enabled = true;
                    card_preview_ability_requirements_image[i].sprite = families_sprite[(int)card.families_in_trio_to_activate_ability[i]];
                }
                else
                {
                    card_preview_ability_requirements_image[i].enabled = false;
                }
            }
        }

    }

    public void hide_card_preview_hud()
    {
        card_preview_hud.SetActive(false);
    }

    public void show_boss_card_preview_hud(BossCard boss_card)
    {
        boss_card_preview_hud.SetActive(true);

        for (int i = 0; i < boss_card.keywords.Length; i++)
        {
            if (i == 0)
            {
                boss_card_keyword_description_text.text = keywords_description[(int)boss_card.keywords[i]];
            }
            else
            {
                boss_card_keyword_description_text.text += "\n\n" + keywords_description[(int)boss_card.keywords[i]];
            }
        }

        if (boss_card.disable_type == Boss_Card_Disable_Type.CHIPS)
        {
            boss_card_disable_price_text.enabled = true;
            boss_card_disable_price_text.text = "<color=yellow>" + boss_card.cost_to_disable_ability + "</color> Chips";

            boss_card_families_to_disable_group.SetActive(false);
        }
        else if (boss_card.disable_type == Boss_Card_Disable_Type.FAMILY)
        {
            boss_card_disable_price_text.enabled = false;
            boss_card_families_to_disable_group.SetActive(true);

            for (int i = 0; i < boss_card_families_to_disable_image.Length; i++)
            {
                if (i < boss_card.current_family_to_disable || i >= boss_card.families_to_disable_card.Length)
                {
                    boss_card_families_to_disable_image[i].enabled = false;
                }
                else
                {
                    boss_card_families_to_disable_image[i].enabled = true;
                    boss_card_families_to_disable_image[i].sprite = families_sprite[(int)boss_card.families_to_disable_card[i]];
                }
            }
        }
    }

    public void spawn_text_boxes(int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            TextBox text_box = Instantiate(text_box_prefab, text_box_pool_parent).GetComponent<TextBox>();
            text_box.gameObject.SetActive(false);
            free_text_boxes.Add(text_box);
        }
    }

    public TextBox get_free_text_box()
    {
        if (free_text_boxes.Count < 1)
        {
            spawn_text_boxes(10);
        }

        int last_index = free_text_boxes.Count - 1;
        TextBox text_box = free_text_boxes[last_index];

        free_text_boxes.RemoveAt(last_index);
        living_text_boxes.Add(text_box);

        return text_box;
    }

    public void add_text_box_to_pool(TextBox text_box)
    {
        living_text_boxes.Remove(text_box);
        free_text_boxes.Add(text_box);

        text_box.transform.SetParent(text_box_pool_parent);
    }

    public void add_message_to_history_panel(string message)
    {
        TextMeshProUGUI text = get_free_text();
        text.gameObject.SetActive(true);
        text.text = message;
        text.transform.SetParent(scroll_view_content);

        TextBox text_box = get_free_text_box();
        text_box.init(message, text_box_panel);

        update_scroll_view = true;
    }

    public void spawn_texts(int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            TextMeshProUGUI text = Instantiate(text_prefab, text_pool_parent).GetComponent<TextMeshProUGUI>();
            free_texts.Add(text);
            text.gameObject.SetActive(false);
        }
    }

    public TextMeshProUGUI get_free_text()
    {
        if (free_texts.Count < 1)
        {
            spawn_texts(10);
        }

        int last_index = free_texts.Count - 1;

        TextMeshProUGUI text = free_texts[last_index];
        free_texts.RemoveAt(last_index);
        living_texts.Add(text);

        return text;
    }

    public void add_all_texts_to_pool()
    {
        for (int i = living_texts.Count - 1; i >= 0 ; i--)
        {
            TextMeshProUGUI text = living_texts[i];

            text.gameObject.SetActive(false);
            text.transform.SetParent(text_pool_parent);
            free_texts.Add(text);
            living_texts.Remove(text);
        }
    }

    public void show_secret_interaction_message(string message)
    {
        secret_interaction_panel.SetActive(true);
        add_message_to_history_panel(message);

        hide_secret_interaction_message_t = 2f;
    }

    public void show_trio_hud()
    {
        trio_hud.SetActive(true);
        make_trio_button.gameObject.SetActive(true);

        Color c = make_trio_image.color;
        c.a = 1f;
        make_trio_image.color = c;

        make_trio_image.enabled = true;
        make_trio_image.transform.position = trio_image_start_position;
    }

    public void hide_trio_hud()
    {
        trio_hud.SetActive(false);
    }

    public void make_trio()
    {
        GI.player_card_game.make_trio();
    }

    public void start_trio_animation()
    {
        make_trio_button.gameObject.SetActive(false);
        trio_animation_t = 1f;
    }

    public void hide_boss_card_preview_hud()
    {
        boss_card_preview_hud.SetActive(false);
    }

    public void show_player_turn_message()
    {
        preparar_fichas_turno();
        fichaDesejada = 0;
    }

    public void show_boss_turn_message()
    {
        preparar_fichas_turno();
        fichaDesejada = 1;
    }

    public void hide_player_turn_message()
    {
        if (fichaDesejada == 0)
            fichaDesejada = -1;
    }

    public void hide_boss_turn_message()
    {
        if (fichaDesejada == 1)
            fichaDesejada = -1;
    }

    public void start_memorization_phase()
    {
        hide_gameplay_hud();
        show_memorization_phase_t = 0.7f;
    }

    public void hide_gameplay_hud()
    {
        card_game_hud.SetActive(false);
    }

    public void show_gameplay_hud()
    {
        card_game_hud.SetActive(true);
    }

    public void end_memorization_phase()
    {
        show_gameplay_hud();
    }

    public void show_card_game_hud()
    {
        card_game_hud.SetActive(true);
        first_person_hud.SetActive(false);
    }

    public void show_first_person_hud()
    {
        first_person_hud.SetActive(true);
        card_game_hud.SetActive(false);
    }

    public void show_interaction_message(string message)
    {
        interaction_panel.SetActive(true);
        interaction_text.text = message;
    }

    public void hide_interaction_message()
    {
        interaction_panel.SetActive(false);
    }

    public void show_pause()
    {
        pause_ui.SetActive(true);
        pause_menu.SetActive(true);
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

    public void stop_game()
    {
        GI.player_card_game.stop_game();
    }

    public void show_tutorial_menu()
    {
        GI.player_card_game.pause_game();

        pause_ui.SetActive(true);
        tutorial_menu.SetActive(true);
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

    public void hide_tutorial_menu()
    {
        GI.player_card_game.unpause_game();

        pause_ui.SetActive(false);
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

    public void hide_pause()
    {
        pause_ui.SetActive(false);
        pause_menu.SetActive(false);
        tutorial_menu.SetActive(false);
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

    public void show_win()
    {
        pause_ui.SetActive(true);
        win_menu.SetActive(true);
    }

    public void show_lose()
    {
        pause_ui.SetActive(true);
        lose_menu.SetActive(true);
    }

    public void show_pause_menu()
    {
        pause_menu.SetActive(true);
        back_to_main_menu_panel.SetActive(false);
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

    public void show_back_to_main_menu_panel()
    {
        pause_menu.SetActive(false);
        back_to_main_menu_panel.SetActive(true);
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

    public void hide_back_to_main_menu_panel()
    {
        back_to_main_menu_panel.SetActive(false);
        pause_menu.SetActive(true);
        GI.audio_player.play(Audio_Type.SWITCH_MENU);
    }

    // @Luana
    // Button on the HUD
    public void toggle_pause()
    {
        if (GI.player_card_game.game_stopped)
        {
            GI.player_card_game.resume_game();
            
        }
        else
        {
            GI.player_card_game.stop_game();
        }
    }

    public void resume()
    {
        if (GI.card_system.playing_card_game)
        {
            GI.player_card_game.resume_game();
        }
        else
        {
            GI.player_first_person.resume_game();
        }
    }

    public void play_again()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void back_to_main_menu()
    {
        SceneManager.LoadScene(0);
    }

    public void quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Used in UI/HUD
    public void play_button_click()
    {
        GI.audio_player.play(Audio_Type.BUTTON_CLICK);
    }

    public void toggle_history_panel()
    {
        history_panel_animation_t = 1f;
        history_panel_page_start_position = history_panel_page_transform.position;
        if (history_panel.activeInHierarchy)
        {
            history_panel_page_end_position = history_panel_page_start_point.position;
        }
        else
        {
            history_panel_page_end_position = history_panel_page_end_point.position;
        }

        return;
        if (history_panel_group == null)
        {
            Debug.LogWarning("Canvas Group");
            return;
        }

        bool abrir = history_panel_group.alpha < 0.5f;

        history_panel_group.alpha = abrir ? 1f : 0f;
        history_panel_group.interactable = abrir;
        history_panel_group.blocksRaycasts = abrir;

        if (abrir)
        {
            update_scroll_view = true;
        }
    }

    private void preparar_fichas_turno()
    {
        if (fichasPreparadas)
            return;

        fichasTurno = new RectTransform[]
        {
        player_turn_message.GetComponent<RectTransform>(),
        boss_turn_message.GetComponent<RectTransform>()
        };

        posicoesVisiveis = new Vector2[2];

        for (int i = 0; i < fichasTurno.Length; i++)
        {
            posicoesVisiveis[i] = fichasTurno[i].anchoredPosition;

            fichasTurno[i].anchoredPosition =
                posicoesVisiveis[i] + Vector2.up * distanciaSubidaFicha;

            fichasTurno[i].gameObject.SetActive(false);
        }

        fichasPreparadas = true;
    }

    private void atualizar_animacao_turno()
    {
        if (!fichasPreparadas)
            return;

        float passo = velocidadeFicha * Time.deltaTime;

        // Primeiro, retira a ficha do turno anterior.
        if (fichaAtual != -1 && fichaAtual != fichaDesejada)
        {
            RectTransform ficha = fichasTurno[fichaAtual];

            Vector2 foraDaTela =
                posicoesVisiveis[fichaAtual]
                + Vector2.up * distanciaSubidaFicha;

            ficha.anchoredPosition = Vector2.MoveTowards(
                ficha.anchoredPosition,
                foraDaTela,
                passo
            );

            if (ficha.anchoredPosition == foraDaTela)
            {
                ficha.gameObject.SetActive(false);
                fichaAtual = -1;
            }

            // A próxima ficha ainda não pode entrar.
            return;
        }

        // Só começa a entrada depois que a anterior saiu.
        if (fichaAtual == -1 && fichaDesejada != -1)
        {
            fichaAtual = fichaDesejada;

            fichasTurno[fichaAtual].anchoredPosition =
                posicoesVisiveis[fichaAtual]
                + Vector2.up * distanciaSubidaFicha;

            fichasTurno[fichaAtual].gameObject.SetActive(true);
        }

        // Desce a ficha atual até a posição visível.
        if (fichaAtual != -1)
        {
            RectTransform ficha = fichasTurno[fichaAtual];

            ficha.anchoredPosition = Vector2.MoveTowards(
                ficha.anchoredPosition,
                posicoesVisiveis[fichaAtual],
                passo
            );
        }
    }
}
