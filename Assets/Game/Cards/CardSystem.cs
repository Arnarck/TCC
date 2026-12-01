using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.Splines;

public class CardSystem : MonoBehaviour
{
    public const int MAX_CARDS_IN_DESK = 16;

    public float memorization_time = 10f;
    public bool start_playing_game;
    public Transform cards_parent;
    public Transform deckPoint;
    public GameObject granny_card_prefab;
    public GameObject pinocchio_card_prefab;
    public GameObject human_frog_card_prefab;
    public GameObject[] cards_prefabs;
    public Transform[] rows_spawn_points;
    public Transform[] columns_spawn_points;
    public Transform[] cards_spawn_points;
    public Boss[] bosses_in_game;

    [Header("INTERNAL")]
    public int current_boss_index;
    public int round_count; // A round is a player turn + a boss turn
    public bool playing_card_game;
    public bool is_player_turn;
    public bool is_memorization_phase;
    public float memorization_phase_t;
    public float start_game_t;
    public Card[] cards_in_desk;

    [Header("Visual Effects")]

    public SplineContainer spline_create;
    public VFXTurn vfxTurn; 
[SerializeField] private ShuffleDeckVFX shuffleDeckVFX;
[SerializeField] private float shuffleDuration = 1.2f;

    [ContextMenu("Fill Desk With Cards")]
    public void DEBUG_spawn_cards_in_desk()
    {
        cards_in_desk = new Card[cards_spawn_points.Length];
        for (int i = 0; i < cards_spawn_points.Length; i++)
        {
            GameObject go = Instantiate(cards_prefabs[Random.Range(0, cards_prefabs.Length)], cards_spawn_points[i]);
            add_card_to_desk(go.GetComponent<Card>(), i);
        }
    }

    [ContextMenu("Remove Cards From Desk")]
    public void DEBUG_remove_cards_from_desk()
    {
        for (int i = 0; i < cards_in_desk.Length; i++)
        {
            Card card = cards_in_desk[i];
            if (card != null)
            {
                DestroyImmediate(card.gameObject);
            }
        }
    }


    private void Awake()
    {
        is_memorization_phase = false;
        GI.card_system = this;
    }

    private void Start()
    {
        current_boss_index = -1; // Incremented at start_game()

        if (start_playing_game)
        {
            start_game();
        }
        else
        {
            end_game();
        }
    }

    private void Update()
    {
        if (GI.player_card_game.game_stopped || !playing_card_game)
        {
            return;
        }

        float dt = Time.deltaTime;

        if (start_game_t > 0f)
        {
            start_game_t -= dt;
            if (start_game_t <= 0f)
            {
                spawn_cards_in_desk();

                // Start player and boss
                GI.player_card_game.start_game();

                // Spawn cards in player hand
                Card card_to_hand_1 = Instantiate(cards_prefabs[Random.Range(0, cards_prefabs.Length)]).GetComponent<Card>();
                Card card_to_hand_2 = Instantiate(cards_prefabs[Random.Range(0, cards_prefabs.Length)]).GetComponent<Card>();
                GI.player_card_game.add_card_to_hand(card_to_hand_1, 0);
                GI.player_card_game.add_card_to_hand(card_to_hand_2, 1);

                start_memorization_phase();

                __start_player_turn();
            }
        }

        if (is_memorization_phase)
        {
            memorization_phase_t -= dt;
            if (memorization_phase_t <= 0f)
            {
                // Ends memorization phase
                is_memorization_phase = false;
                GI.player_card_game.enable_gameplay_camera_view();
                GI.player_hud.end_memorization_phase();
                
                // Animation
                for (int i = 0; i < cards_in_desk.Length; i++)
                {
                    cards_in_desk[i].to_turn.Active();
                }

                // Reorder phase 2 card ability position
                //@TODO: Player cancels the card
                if (GI.boss.type == Boss_Type.CAT 
                    && GI.boss.is_phase_2 && 
                    GI.boss.is_card_in_desk(Boss_Abilities.REMOVE_PLAYER_POINTS_WHEN_SELECTING_A_CARD_FROM_A_ROW))
                {
                    GI.boss.spawn_multicard_selector_in_desk(GI.boss.remove_points_cards_collider, rows_spawn_points);
                    GI.player_hud.add_message_to_history_panel("<b>Wonderland: </b>A new row was infected. Selecting a card from this " +
                                                               "row will consume 5 Chips");
                }
            }
        }
    }

    public GameObject get_card_prefab(Card_Type type)
    {
        for (int i = 0; i < cards_prefabs.Length; i++)
        {
            if (cards_prefabs[i].GetComponent<Card>().type == type)
            {
                return cards_prefabs[i];
            }
        }

        return null;
    }

    public int remove_card_from_desk(Card card)
    {
        for (int i = 0; i < cards_in_desk.Length; i++)
        {
            if (cards_in_desk[i] == card)
            {
                cards_in_desk[i] = null;
                return i;
            }
        }

        return -1;
    }

    public void add_card_to_desk(Card card, int index)
    {
        cards_in_desk[index] = card;

        Transform spawn_point = cards_spawn_points[index];
        card.transform.SetParent(cards_parent);
        //card.transform.position = spawn_point.position;   @VITOR
        //card.transform.rotation = spawn_point.rotation;  @VITOR
        
        card.distribute_cards(deckPoint, spawn_point);        //@VITOR
        card.add_to_desk();
    }

    public void spawn_next_boss()
    {
        current_boss_index++;

        if (current_boss_index < bosses_in_game.Length)
        {
            GI.boss = bosses_in_game[current_boss_index];
            GI.boss.init();
        }
        else
        {
            GI.player_card_game.win();
        }
    }

    public void start_game()
    {
        playing_card_game = true;
        round_count = 0;
        GI.player_card_game.init();
        GI.player_first_person.gameObject.SetActive(false);
        GI.player_hud.show_card_game_hud();
        GI.player_hud.add_all_texts_to_pool();
        GI.player_hud.hide_gameplay_hud();
        GI.player_hud.update_rounds_until_memorization_phase();

        spawn_next_boss();
        remove_cards_from_desk();

        start_game_t = 4.2f;
    }

    public void end_game()
    {
        playing_card_game = false;
        GI.player_card_game.gameObject.SetActive(false);
        GI.boss.gameObject.SetActive(false);
        GI.player_first_person.init();
        GI.player_hud.show_first_person_hud();
    }

    public void update_turn()
    {
        GI.audio_player.play(Audio_Type.SWITCH_TURN);
        if (is_player_turn)
        {
            // Player Turn ends. Switch to boss turn
            is_player_turn = false;
            GI.boss.start_turn();
            GI.player_hud.hide_player_turn_message();
            GI.player_hud.show_boss_turn_message(); 
            vfxTurn.OnLight();

            GI.player_hud.hide_trio_hud();
            for (int i = 0; i < GI.player_card_game.selected_cards.Count; i++)
            {
                GI.player_card_game.deselect_card(GI.player_card_game.selected_cards[i]);
                i--;
            }

            // Demote SLEEPING BEAUTY
            if (GI.player_card_game.is_card_in_hand(Card_Type.SLEEPING_BEAUTY))
            {
                for (int i = 0; i < GI.player_card_game.cards_in_hand.Length; i++)
                {
                    Card current_card = GI.player_card_game.cards_in_hand[i];
                    if (current_card && current_card.type == Card_Type.SLEEPING_BEAUTY)
                    {
                        current_card.remove_points(2);
                        current_card.play_demote_vfx();

                        GI.player_hud.add_message_to_history_panel("<b>SLEEPING BEAUTY: </b><b>DEMOTED</b> by 2 points");
                    }
                }
            }

            // Annoying Dwarf damages player
            if (GI.player_card_game.is_card_in_hand(Card_Type.ANNOYING_DWARF))
            {
                GI.player_card_game.take_damage(5);
                GI.player_hud.add_message_to_history_panel("<b>ANNOYING DWARF: </b>Is in hand. Player damaged by 2 points");
            }

            // Remove points after some turns
            for (int i = 0; i < GI.player_card_game.cards_in_hand.Length; i++)
            {
                Card current_card = GI.player_card_game.cards_in_hand[i];
                if (current_card && current_card.remove_points_t > 0)
                {
                    current_card.remove_points_t--;
                    if (current_card.remove_points_t <= 0)
                    {
                        current_card.remove_points(current_card.points_to_remove_after_x_turns);
                        GI.player_hud.add_message_to_history_panel("<b>" + current_card.type + "</b> <b>DEMOTED</b> by " 
                                                                    + current_card.points_to_remove_after_x_turns + " points");
                    }
                }
            }
        }
        else
        {
            // Boss turn ends. Switch to player turn
            // Decrease cards disabled time
            for (int i = 0; i < GI.boss.cards_in_desk.Length; i++)
            {
                BossCard current_card = GI.boss.cards_in_desk[i];
                if (current_card && current_card.turn_off_t > 0)
                {
                    current_card.turn_off_t--;
                }
            }

            round_count++;
            if (round_count % 3 == 0)
            {
                // Memorization Phase
               // remove_cards_from_desk();
               // spawn_cards_in_desk();
                //start_memorization_phase();
                StartCoroutine(ReshuffleDesk());
            }
            vfxTurn.OffLight();
            __start_player_turn();
            GI.player_hud.update_rounds_until_memorization_phase();
        }
    }
    private IEnumerator ReshuffleDesk()
    {
       start_memorization_phase();

        if (shuffleDeckVFX != null)
        {
            shuffleDeckVFX.Active();
            yield return new WaitForSeconds(shuffleDuration);
        }

        remove_cards_from_desk();

        spawn_cards_in_desk();

       
    }
    public void start_memorization_phase()
    {
        GI.audio_player.play(Audio_Type.START_MEMORIZATION_PHASE);
        is_memorization_phase = true;
        memorization_phase_t = memorization_time;
        GI.player_hud.start_memorization_phase();
        GI.player_card_game.enable_memorization_phase_camera_view();
    }

    public void spawn_cards_in_desk()
    {
        cards_in_desk = new Card[cards_spawn_points.Length];
        for (int i = 0; i < cards_spawn_points.Length; i++)
        {
            Card card_to_spawn = cards_prefabs[Random.Range(0, cards_prefabs.Length)].GetComponent<Card>();

            // Spawn a card
            GameObject go = Instantiate(card_to_spawn.gameObject, cards_parent);
            Card card = go.GetComponent<Card>();
            add_card_to_desk(card, i);

            card.to_turn.Active();
        }
    }

    public void remove_cards_from_desk()
    {
        for (int i = 0; i < cards_in_desk.Length; i++)
        {
            Card card = cards_in_desk[i];
            if (card != null)
            {
                Destroy(card.gameObject);
            }
        }
    }

    public void __start_player_turn()
    {
        is_player_turn = true;
        GI.player_card_game.start_turn();
        GI.player_hud.hide_boss_turn_message();
        GI.player_hud.show_player_turn_message();
    }

}