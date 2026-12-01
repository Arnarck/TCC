using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class PlayerController : MonoBehaviour
{
    public const int MAX_CARDS_IN_HAND = 5;
    public const int MAX_TOKENS_FROM_THREE_PIGS_INTERACTION = 3;

    public Camera player_camera;
    public Transform card_preview_point;
    public Transform[] trio_spawn_points;
    public Transform[] cards_spawn_points;
    public List<Card> selected_cards;
    public Card[] cards_in_hand;

    [Header("CAMERA ANIMATION")]
    public Transform camera_points_parent;
    public float update_camera_point_animation_speed;

    [Header("Card Preview Animation")]
    public float card_preview_animation_speed;
    
    [Header("VFX")]
    public AbilityVFX abilityVFX;


    [Header("INTERNAL")]
    public bool game_started;
    public int health;
    public int current_trio_card_to_activate_ability;
    public int actions_remaining;
    public bool game_stopped;
    public int current_camera_point;
    public bool game_over;
    public bool applying_trio_card_abilities;
    public bool do_update_camera_point_animation;
    public bool improve_upcoming_pinocchios;
    public float activate_trio_cards_abilities_t;
    public float update_turn_t;
    public float activate_trio_cards_attacks_t;
    public int current_trio_card_to_activate_attack;
    public int previous_camera_point;
    public float update_camera_point_t;
    public int gain_tokens_from_three_pigs_interaction_count;
    public float card_preview_animation_t;
    public float show_win_t;
    public float show_lose_t;
    public bool making_trio;
    public int previous_health;
    public Vector3 card_in_preview_start_position;
    public Vector3 card_in_preview_end_position;
    public Quaternion card_in_preview_start_rotation;
    public Quaternion card_in_preview_end_rotation;
    public Vector3 camera_start_position;
    public Quaternion camera_start_rotation;
    public Transform card_in_preview_transform;
    private int first_selected_hand_index = -1;
    public Card card_in_preview;
    public BossCard boss_card_in_preview;
    public List<Card> cards_in_trio;
    public List<Card_Type> card_types_in_trio;
    public Transform[] camera_points;
    public Family_Type[] families_in_trio;

    


    void Awake()
    {
        GI.player_card_game = this;
    }

    private void Start()
    {
        resume_game();

        gain_tokens_from_three_pigs_interaction_count = 3;
        families_in_trio = new Family_Type[3];

        camera_points = new Transform[camera_points_parent.childCount];
        for (int i = 0; i < camera_points.Length; i++)
        {
            camera_points[i] = camera_points_parent.GetChild(i);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (show_win_t > 0f)
        {
            show_win_t -= dt;
            if (show_win_t <= 0f)
            {
                pause_game();
                GI.player_hud.show_win();
                GI.audio_player.play(Audio_Type.PLAYER_WIN);
            }
        }

        if (show_lose_t > 0f)
        {
            show_lose_t -= dt;
            if (show_lose_t <= 0f)
            {
                pause_game();
                GI.player_hud.show_lose();
                GI.audio_player.play(Audio_Type.PLAYER_LOSE);
            }
        }

        if (game_over)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (game_stopped) { resume_game(); }
            else              { stop_game(); }
        }

        if (update_camera_point_t > 0f)
        {
            update_camera_point_t -= dt * update_camera_point_animation_speed;
            if (update_camera_point_t <= 0f)
            {
                update_camera_point_t = 0f;
                if (current_camera_point == 4)
                {
                    GI.boss.animator.SetTrigger("CameraDiscomfort");
                }
            }

            Transform start = camera_points[previous_camera_point];
            Transform target = camera_points[current_camera_point];

            player_camera.transform.position = Vector3.Lerp(start.position, target.position, 1f - update_camera_point_t);
            player_camera.transform.rotation = Quaternion.Lerp(start.rotation, target.rotation, 1f - update_camera_point_t);
        }


        if (GI.card_system.is_memorization_phase || !GI.card_system.is_player_turn || game_stopped)
        {
            return;
        }

        { // Update Camera
            if (!has_a_card_in_preview() && !making_trio && selected_cards.Count < 3)
            {
                if (Input.GetKeyDown(KeyCode.W))
                {
                    update_camera_point(current_camera_point + 1);
                }
                else if (Input.GetKeyDown(KeyCode.S))
                {
                    update_camera_point(current_camera_point - 1);
                }
            }
        }

        { // Select Card
            if (Input.GetMouseButtonDown(0) && !has_a_card_in_preview() && update_camera_point_t <= 0f && !making_trio)
            {
                // Selects a card

                Ray ray = player_camera.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, Mathf.Infinity, 1 << 6))
                {
                    CardCollider card_collider = hit.collider.gameObject.GetComponent<CardCollider>();
                    Card card = card_collider.card;
                    BossCard boss_card = card_collider.boss_card;

                    if (card)
                    {
                        if (card.is_in_desk)
                        {
                            if (selected_cards.Count > 0)
                            {
                                GI.audio_player.play(Audio_Type.COLLECT_CARD_FROM_DESK);

                                Card card_to_move_to_desk = selected_cards[selected_cards.Count - 1];

                                // 1) tira da seleção SEM disparar reorder
                                selected_cards.Remove(card_to_move_to_desk);
                                card_to_move_to_desk.select_card.Active();
                                card_to_move_to_desk.hide_card_ability_description_canvas();
                                if (selected_cards.Count == 0) first_selected_hand_index = -1;

                                // 2) acha e libera o slot na mão
                                int index_in_hand = -1;
                                for (int i = 0; i < cards_in_hand.Length; i++)
                                {
                                    if (cards_in_hand[i] == card_to_move_to_desk)
                                    {
                                        cards_in_hand[i] = null;
                                        index_in_hand = i;
                                        break;
                                    }
                                }

                                if (index_in_hand < 0)
                                {
                                    Debug.LogError("Swap abortado: carta selecionada não está em cards_in_hand.");
                                }
                                else
                                {
                                    int index_in_desk = GI.card_system.remove_card_from_desk(card);
                                    add_card_to_hand(card, index_in_hand, true);
                                    GI.card_system.add_card_to_desk(card_to_move_to_desk, index_in_desk);

                                    // 3) reorder só uma vez, no final
                                    reorder_hand_by_selection();

                                    // 4) HUD coerente
                                    if (selected_cards.Count < 3) GI.player_hud.hide_trio_hud();

                                    decrease_actions_remaining();
                                }
                            }
   
                            else if (has_available_space_in_hand())
                            {
                                // Add card to hand
                                GI.audio_player.play(Audio_Type.COLLECT_CARD_FROM_DESK);
                                int index_in_desk = GI.card_system.remove_card_from_desk(card);
                                card.vfx_steal.pontoA = GI.card_system.cards_spawn_points[index_in_desk];

                                int first_available_index = -1;
                                for (int i = 0; i < cards_in_hand.Length; i++)
                                {
                                    if (cards_in_hand[i] == null)
                                    {
                                        first_available_index = i;
                                        break;
                                    }
                                }
                                add_card_to_hand(card, first_available_index, animate: true);
                                decrease_actions_remaining();
                            }
                        }
                        else if (!card.is_in_desk && is_card_in_hand(card))
                        {
                            if (selected_cards.Contains(card))
                            {
                                GI.audio_player.play(Audio_Type.SELECT_CARD_IN_HAND);
                                deselect_card(card);
                                GI.player_hud.hide_trio_hud();
                            }
                            else if (selected_cards.Count < 3)
                            {
                                GI.audio_player.play(Audio_Type.SELECT_CARD_IN_HAND);
                                select_card(card);
                                if (selected_cards.Count == 3 && actions_remaining > 0)
                                {
                                    GI.player_hud.show_trio_hud();
                                    GI.audio_player.play(Audio_Type.THREE_CARDS_SELECTED);
                                }
                            }
                        }
                    }
                    else if (boss_card && boss_card.disable_type == Boss_Card_Disable_Type.CHIPS)
                    {
                        if (health >= boss_card.cost_to_disable_ability)
                        {
                            boss_card.disable_ability();
                            decrease_actions_remaining();

                            take_damage(boss_card.cost_to_disable_ability);

                            int available_index = get_first_available_index_in_hand();
                            if (boss_card.ability_type == Boss_Abilities.DEMOTE_CARD_BY_X_POINTS && available_index > -1)
                            {
                                Card dizziness_card = Instantiate(GI.boss.dizzinnes_card_prefab).GetComponent<Card>();
                                add_card_to_hand(dizziness_card, available_index);
                            }
                        }
                    }
                }
            }
            else if (Input.GetMouseButtonDown(1) && update_camera_point_t <= 0f && !making_trio)
            {
                // Previews a card

                Ray ray = player_camera.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, Mathf.Infinity, 1 << 6))
                {
                    CardCollider card_collider = hit.collider.gameObject.GetComponent<CardCollider>();
                    Card card = card_collider.card;
                    BossCard boss_card = card_collider.boss_card;

                    if (card && !card.is_in_desk && !selected_cards.Contains(card) && !cards_in_trio.Contains(card) && 
                        selected_cards.Count < 3)
                    {
                        GI.audio_player.play(Audio_Type.SELECT_CARD_IN_HAND);
                        if (card_in_preview == card)
                        {
                            int index = get_card_in_hand_index(card);
                            card_in_preview = null;

                            set_card_preview_animation_values(card.transform, cards_spawn_points[index]);
                            GI.player_hud.hide_card_preview_hud();
                            card.hide_card_ability_description_canvas();
                        }
                        else if (!has_a_card_in_preview())
                        {
                            card_in_preview = card;

                            set_card_preview_animation_values(card_in_preview.transform, card_preview_point);
                            GI.player_hud.show_card_preview_hud(card_in_preview);
                            card.show_card_ability_description_canvas();
                        }
                    }
                    else if (boss_card)
                    {
                        GI.audio_player.play(Audio_Type.SELECT_CARD_IN_HAND);
                        if (boss_card_in_preview == boss_card)
                        {
                            int index = GI.boss.get_card_in_desk_index(boss_card);
                            boss_card_in_preview = null;

                            set_card_preview_animation_values(boss_card.transform, GI.boss.cards_spawn_points[index]);
                            GI.player_hud.hide_boss_card_preview_hud();
                            boss_card.hide_card_ability_description_canvas();
                        }
                        else if (!has_a_card_in_preview())
                        {
                            boss_card_in_preview = boss_card;
                            boss_card_in_preview.hide_card_ability_description_canvas();

                            if (current_camera_point != 1)
                            {
                                update_camera_point(1);
                            }

                            set_card_preview_animation_values(boss_card_in_preview.transform, card_preview_point);
                            GI.player_hud.show_boss_card_preview_hud(boss_card);
                            boss_card.show_card_ability_description_canvas();
                        }
                    }
                }
            }
        }

        { // Card preview animation
            if (card_preview_animation_t > 0f)
            {
                card_preview_animation_t -= dt*card_preview_animation_speed;
                if (card_preview_animation_t <= 0f)
                {
                    card_preview_animation_t = 0f;
                }

                do_preview_card_animation(card_in_preview_transform.transform);
            }
        }

        if (update_turn_t > 0f)
        {
            update_turn_t -= dt;
            if (update_turn_t <= 0f)
            {
                maybe_update_turn();
            }

        }

        if (activate_trio_cards_attacks_t > 0f)
        {
            activate_trio_cards_attacks_t -= dt;
            if (activate_trio_cards_attacks_t <= 0f)
            {
                current_trio_card_to_activate_attack++;

                Card card = cards_in_trio[current_trio_card_to_activate_attack];
                card.do_attack();
                card.disable_from_trio();
                GI.audio_player.play(Audio_Type.DELETE_PLAYER_CARD);

                if (current_trio_card_to_activate_attack < cards_in_trio.Count - 1)
                {
                    activate_trio_cards_attacks_t = 2f;
                }
                else
                {
                    applying_trio_card_abilities = false;
                    making_trio = false;
                    if (can_update_turn())
                    {
                        update_turn_t = 2f;
                    }
                }
            }
        }

        // Activate trio cards abilities
        if (activate_trio_cards_abilities_t > 0f)
        {
            activate_trio_cards_abilities_t -= dt;
            if (activate_trio_cards_abilities_t <= 0f)
            {
                current_trio_card_to_activate_ability++;

                Card card = cards_in_trio[current_trio_card_to_activate_ability];
                card.active_card.Active(transform.position, transform.rotation); // VFX
                activate_card_ability(card);

                // Enable next card (if there is any)
                if (current_trio_card_to_activate_ability < cards_in_trio.Count - 1)
                {
                    activate_trio_cards_abilities_t = 2f;
                }
                else
                {
                    activate_trio_cards_attacks_t = 2f;
                }
            }
        }

        { // Make Trio
            if (Input.GetKeyDown(KeyCode.Space) && selected_cards.Count == 3 && actions_remaining > 0 && !making_trio)
            {
                make_trio();
            }
        }
    }

    public void make_trio()
    {
        making_trio = true;
        GI.player_hud.start_trio_animation();
        GI.audio_player.play(Audio_Type.MAKE_TRIO);

        // Place cards in desk
        for (int i = 0; i < 3; i++)
        {
            Card card = selected_cards[0];
            remove_card_from_hand(card);

            if (i == 0 && GI.boss.is_card_in_desk(Boss_Abilities.DESTROY_TRIO_CARD_ON_THE_LEFT))
            {
                GI.player_hud.add_message_to_history_panel("<b>Tough Shell: </b>A card from Trio was destroyed");
                card.destroy();
            }
            else
            {
                cards_in_trio.Add(card);
                card_types_in_trio.Add(card.type);
                families_in_trio[i] = card.family_type;

                update_trio_card_position(card);
            }
        }

        bool can_make_secret_interactions = true;
        for (int i = 0; i < cards_in_trio.Count; i++)
        {
            Card card = cards_in_trio[i];

            // Disable boss cards abilities
            for (int j = 0; j < GI.boss.cards_in_desk.Length; j++)
            {
                BossCard boss_card = GI.boss.cards_in_desk[j];
                if (boss_card &&
                    boss_card.disable_type == Boss_Card_Disable_Type.FAMILY &&
                    cards_in_trio[i].family_type == boss_card.families_to_disable_card[boss_card.current_family_to_disable])
                {
                    boss_card.current_family_to_disable++;
                    if (boss_card.current_family_to_disable >= boss_card.families_to_disable_card.Length)
                    {
                        boss_card.disable_ability();
                    }
                }
            }

            // Interactions
            if (can_make_secret_interactions)
            {
                if (card.type == Card_Type.BIG_BAD_WOLF && (card_types_in_trio.Contains(Card_Type.WOODEN_HOUSE_PIG) ||
                                                            card_types_in_trio.Contains(Card_Type.BRICK_HOUSE_PIG) ||
                                                            card_types_in_trio.Contains(Card_Type.STRAW_HOUSE_PIG)))
                {
                    can_make_secret_interactions = false;

                    card.add_points(card.attack_amount);
                    card.ignore_card_ability = true;

                    int index = card_types_in_trio.IndexOf(Card_Type.WOODEN_HOUSE_PIG);
                    if (index == -1) index = card_types_in_trio.IndexOf(Card_Type.BRICK_HOUSE_PIG);
                    if (index == -1) index = card_types_in_trio.IndexOf(Card_Type.STRAW_HOUSE_PIG);

                    Card card_Destroyed = destroy_card_from_trio(index);
                    card_Destroyed.gameObject.SetActive(true);
                    card_Destroyed.PlayVFXWolfEatPig();

                    if (index < i)
                    {
                        i--;
                    }

                    GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> <b>BIG BAD WOLF</b> has been <b>IMRPOVED</b> by its base points. " +
                                                                  "However, <b>" + card_Destroyed.type.ToString().Replace('_', ' ') + 
                                                                  "</b> has been destroyed");
                }
                else if (card.type == Card_Type.LITTLE_RED_RIDING_HOOD && card_types_in_trio.Contains(Card_Type.BIG_BAD_WOLF) &&
                        has_available_space_in_hand())
                {
                    can_make_secret_interactions = false;
                    card.ignore_card_ability = true;

                    Card card_to_spawn = Instantiate(GI.card_system.granny_card_prefab).GetComponent<Card>();
                    add_card_to_hand(card_to_spawn, get_first_available_index_in_hand());

                    destroy_card_from_trio(card_types_in_trio.IndexOf(Card_Type.BIG_BAD_WOLF));

                    GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> A <b>GRANNY</b> has been spawned in hand. " +
                                                                  "However, <b>BIG BAD WOLF</b> has been destroyed");
                }
                else if (card.type == Card_Type.BAD_WITCH && card_types_in_trio.Contains(Card_Type.SLEEPING_BEAUTY))
                {
                    can_make_secret_interactions = false;
                    card.ignore_card_ability = true;

                    int sleeping_beauty_index = card_types_in_trio.IndexOf(Card_Type.SLEEPING_BEAUTY);
                    cards_in_trio[sleeping_beauty_index].remove_points(cards_in_trio[sleeping_beauty_index].attack_amount);

                    sabotage_random_boss_ability();

                    GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> A random boss ability has been <b>SABOTAGED</b>. However, " +
                                                                  "<b>SLEEPING BEAUTY</b> now has zero attack points");
                }
                else if (card.type == Card_Type.GRANNY && card_types_in_trio.Contains(Card_Type.BRICK_HOUSE_PIG))
                {
                    can_make_secret_interactions = false;
                    card.ignore_card_ability = true;

                    card.add_points(4);

                    int card_index = card_types_in_trio.IndexOf(Card_Type.BRICK_HOUSE_PIG);
                    cards_in_trio[card_index].add_points(4);

                    GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> <b>GRANNY</b> and <b>BRICK HOUSE PIG</b> were <b>IMPROVED</b> by " +
                                                                  "4 points");
                }
                else if (card.type == Card_Type.GRANNY && card_types_in_trio.Contains(Card_Type.LITTLE_RED_RIDING_HOOD))
                {
                    can_make_secret_interactions = false;
                    card.ignore_card_ability = true;

                    int card_index = card_types_in_trio.IndexOf(Card_Type.LITTLE_RED_RIDING_HOOD);
                    cards_in_trio[card_index].add_points(6);

                    GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> <b>LITTLE RED RIDING HOOD</b> has been <b>IMPROVED</b> by 6 points");
                }
                else if (card.type == Card_Type.GEPETTO && card_types_in_trio.Contains(Card_Type.PINOCCHIO))
                {
                    can_make_secret_interactions = false;
                    card.ignore_card_ability = true;

                    int card_index = card_types_in_trio.IndexOf(Card_Type.PINOCCHIO);
                    cards_in_trio[card_index].add_points(3);

                    improve_upcoming_pinocchios = true;

                    GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> <b>PINOCCHIO</b> has been <b>IMPROVED</b> by 3 points");
                }
                else if (card.type == Card_Type.BAD_WITCH && card_types_in_trio.Contains(Card_Type.PINOCCHIO) && 
                                                                has_available_space_in_hand())
                {
                    can_make_secret_interactions = false;
                    card.ignore_card_ability = true;

                    Card card_to_spawn = Instantiate(GI.card_system.pinocchio_card_prefab).GetComponent<Card>();
                    card_to_spawn.attack_1 = Attack_Type.DAMAGE_PLAYER;
                    add_card_to_hand(card_to_spawn, get_first_available_index_in_hand());

                    GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> A <b>PINOCCHIO</b> was spawned in hand. However, its attack points " +
                                                                  "will damage the player");
                }
                else if (card.type == Card_Type.WOODEN_HOUSE_PIG && 
                            card_types_in_trio.Contains(Card_Type.STRAW_HOUSE_PIG) &&
                            card_types_in_trio.Contains(Card_Type.BRICK_HOUSE_PIG) &&
                            gain_tokens_from_three_pigs_interaction_count > 0)
                {
                    abilityVFX.ThreeLittlePigsVFX(3 - gain_tokens_from_three_pigs_interaction_count);
                    gain_tokens_from_three_pigs_interaction_count--;
                    add_health(2);

                    GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> <b>PLAYER</b> has been <b>IMPROVED</b> by 2 points");
                }
                else if (card.type == Card_Type.PUSS_IN_BOOTS && (card_types_in_trio.Contains(Card_Type.BAD_WITCH) ||
                                                                    card_types_in_trio.Contains(Card_Type.BIG_BAD_WOLF)))
                {
                    if (card.attack_1 == Attack_Type.HEAL_PLAYER || card.attack_2 == Attack_Type.HEAL_PLAYER)
                    {
                        card.add_points(card.attack_amount);
                        GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> <b>PUSS IN BOOTS</b> has been <b>IMPROVED</b> by its base attack " +
                                                                      "points");
                    }
                    else
                    {
                        GI.player_hud.show_secret_interaction_message("<b>Secret Interaction:</b> <b>PUSS IN BOOTS</b> does not <b>HEAL</b> player. Interaction " +
                                                                      "will be ignored");
                    }
                }
            }
        }

        if (can_make_secret_interactions)
        {
            // Interaction didn't happened
            activate_trio_cards_abilities_t = 1f;
        }
        else
        {
            // Interaction happened
            activate_trio_cards_abilities_t = 4f;
        }
        current_trio_card_to_activate_ability = -1;
        current_trio_card_to_activate_attack = -1;
        applying_trio_card_abilities = true;

        // Reorder cards in hand
        reorder_cards_in_hand();

        // Activate Sleeping Beauty ability
        if (is_card_in_hand(Card_Type.SLEEPING_BEAUTY))
        {
            for (int i = 0; i < cards_in_hand.Length; i++)
            {
                Card current_card = cards_in_hand[i];
                if (current_card && current_card.type == Card_Type.SLEEPING_BEAUTY)
                {
                    activate_card_ability(current_card);
                }
            }
        }

        decrease_actions_remaining();
    }

    public void set_card_preview_animation_values(Transform start, Transform end)
    {
        card_in_preview_transform = start;

        card_in_preview_start_position = start.position;
        card_in_preview_start_rotation = start.rotation;

        card_in_preview_end_position = end.position;
        card_in_preview_end_rotation = end.rotation;

        card_preview_animation_t = 1f;
    }

    public void do_preview_card_animation(Transform card)
    {
        card.position = Vector3.Lerp(card_in_preview_start_position, card_in_preview_end_position, 1f - card_preview_animation_t);
        card.rotation = Quaternion.Slerp(card_in_preview_start_rotation, card_in_preview_end_rotation, 1f - card_preview_animation_t);
    }

    public bool has_a_card_in_preview()
    {
        if (card_in_preview)      { return true; }
        if (boss_card_in_preview) { return true; }

        return false;
    }

    public int get_card_in_hand_index(Card card)
    {
        for (int i = 0; i < cards_in_hand.Length; i++)
        {
            if (cards_in_hand[i] && cards_in_hand[i] == card)
            {
                return i;
            }
        }

        return -1;
    }

    public void update_camera_point(int next_point, bool update_immediately = false)
    {
        previous_camera_point = current_camera_point;
        current_camera_point = Mathf.Clamp(next_point, 0, camera_points.Length - 1);

        if (update_immediately)
        {
            player_camera.transform.position = camera_points[current_camera_point].position;
            player_camera.transform.rotation = camera_points[current_camera_point].rotation;
        }
        else
        {
            do_update_camera_point_animation = true;
            update_camera_point_t = 1f;
        }
    }

    public void sabotage_random_boss_ability()
    {
        BossCard card_to_sabotage = GI.boss.get_a_random_card_from_desk();
        if (card_to_sabotage)
        {
            card_to_sabotage.turn_off(1);
        }
    }

    public void spawn_card_in_trio(GameObject card_prefab, int index)
    {
        Card card_to_spawn = Instantiate(card_prefab).GetComponent<Card>();

        cards_in_trio[index]      = card_to_spawn;
        card_types_in_trio[index] = card_to_spawn.type;
        families_in_trio[index]   = card_to_spawn.family_type;
        update_trio_card_position(card_to_spawn);
    }

    public Card destroy_card_from_trio(int index)
    {
        Card card = cards_in_trio[index];
        cards_in_trio[index].destroy();
        cards_in_trio.RemoveAt(index);
        card_types_in_trio.RemoveAt(index);
        families_in_trio[index] = Family_Type.COUNT;
        return card;
    }

    public int get_first_available_index_in_hand()
    {
        for (int i = 0; i < cards_in_hand.Length; i++)
        {
            if (!cards_in_hand[i])
            {
                return i;
            }
        }

        return -1;
    }

    public void reorder_cards_in_hand()
    {
        int first_available_index = -1;
        for (int i = 0; i < cards_in_hand.Length; i++)
        {
            if (cards_in_hand[i] == null && first_available_index < 0)
            {
                // Sets the first available index
                first_available_index = i;
            }
            else if (cards_in_hand[i] != null && first_available_index >= 0)
            {
                // Moves the card to the first available index
                Card card = cards_in_hand[i];
                cards_in_hand[first_available_index] = card;
                cards_in_hand[i] = null;

                Transform spawn_point = cards_spawn_points[first_available_index];
                //card.transform.position = spawn_point.position;
                //card.transform.rotation = spawn_point.rotation;
                
                card.MoveCard(card.transform, spawn_point, 5f);

                i = first_available_index;
                first_available_index = -1;
            }
        }
    }

    public bool are_all_families_in_trio(Family_Type[] families)
    {
        List<Family_Type> trio_families    = families_in_trio.ToList();
        List<Family_Type> ability_families = families.ToList();

        for (int i = 0; i < trio_families.Count; i++)
        {
            for (int j = 0; j < ability_families.Count; j++)
            {
                if (trio_families[i] == ability_families[j])
                {
                    trio_families.RemoveAt(i);
                    ability_families.RemoveAt(j);

                    i--;
                    break;
                }
            }
        }

        if (ability_families.Count == 0) { return true; }
        else                             { return false; }
    }

    public bool is_family_type_in_trio(Family_Type family)
    {
        for (int i = 0; i < cards_in_trio.Count; i++)
        {
            if (cards_in_trio[i].family_type == family)
            {
                return true;
            }
        }

        return false;
    }

    public int family_count_in_trio(Family_Type family)
    {
        int count = 0;
        for (int i = 0; i < cards_in_trio.Count; i++)
        {
            if (cards_in_trio[i].family_type == family)
            {
                count++;
            }
        }

        return count;
    }

    public void activate_card_ability(Card card)
    {
        int card_index = cards_in_trio.IndexOf(card);
        GI.audio_player.play(Audio_Type.ACTIVATE_PLAYER_CARD_ABILITY);

        if (card.ignore_card_ability) { return; }

        switch (card.type)
        {
            case Card_Type.STRAW_HOUSE_PIG:
                {
                    if (are_all_families_in_trio(card.families_in_trio_to_activate_ability))
                    {
                        for (int i = card_index + 1; i < cards_in_trio.Count; i++)
                        {
                            cards_in_trio[i].add_points(2);
                              cards_in_trio[i].play_promote_vfx();
                        }

                        GI.player_hud.add_message_to_history_panel("<b>STRAW HOUSE PIG: </b>Cards on the right were <b>PROMOTED</b> " +
                                                                    "by 2 points");
                    }
                    else
                    {
                        GI.player_hud.add_message_to_history_panel("<b>STRAW HOUSE PIG: </b>Not all families needed are in trio. " +
                                                                    "Ability will be ignored");
                    }
                } break;
            case Card_Type.WOODEN_HOUSE_PIG:
                {
                    if (are_all_families_in_trio(card.families_in_trio_to_activate_ability))
                    {
                        if (card_index < cards_in_trio.Count - 1)
                        {
                            Card card_on_the_right = cards_in_trio[card_index + 1];
                            card_on_the_right.swap_attacks();
                            GI.player_hud.add_message_to_history_panel("<b>WOODEN HOUSE PIG: </b><b>" + 
                                                                       card_on_the_right.type.ToString().Replace('_', ' ') + 
                                                                       "</b> was <b>SWAPPED</b>");
                        }
                        else
                        {
                            card.swap_attacks();
                            GI.player_hud.add_message_to_history_panel("<b>WOODEN HOUSE PIG: </b>Self <b>SWAP</b>");
                        }
                    }
                    else
                    {
                        GI.player_hud.add_message_to_history_panel("<b>WOODEN HOUSE PIG: </b>Not all families needed are in trio. " +
                                                                    "Ability will be ignored");
                    }
                } break;
            case Card_Type.BRICK_HOUSE_PIG:
                {
                    card.add_points(2);
                    card.play_promote_vfx();

                    string s = "<b>BRICK HOUSE PIG: </b><b>PROMOTED</b> by 2 points";
                    if (card_index > 0)
                    {
                        for (int i = card_index - 1; i >= 0; i--)
                        {
                            cards_in_trio[i].remove_points(2);
                            cards_in_trio[i].play_demote_vfx();
                        }

                        s += ". Cards on the left were <b>DEMOTED</b> by 2 points";
                    }

                    GI.player_hud.add_message_to_history_panel(s);
                }
                break;
            case Card_Type.UGLY_DUCK:
                {
                    if (!cards_in_trio.Contains(card))
                    {
                        card.add_points(2);
                        card.play_promote_vfx();

                        GI.player_hud.add_message_to_history_panel("<b>UGLY DUCK: </b><b>PROMOTED</b> by 2 points " +
                                                                   "(" + (card.promoted_at_start_of_turn_count + 1) + "/10)");
                    }
                    else
                    {
                        GI.player_hud.add_message_to_history_panel("<b>UGLY DUCK: </b>Ability isn't activated in trio");
                    }
                } break;
            case Card_Type.GEPETTO:
                {
                    if (are_all_families_in_trio(card.families_in_trio_to_activate_ability) && card_index == 1)
                    {
                        cards_in_trio[0].add_points(2);
                        cards_in_trio[0].play_promote_vfx();
                        cards_in_trio[2].add_points(2);
                        cards_in_trio[2].play_promote_vfx();
                        GI.player_hud.add_message_to_history_panel("<b>GEPETTO: </b>Adjacent cards were <b>PROMOTED</b> by 2 points");
                    }
                    else
                    {
                        GI.player_hud.add_message_to_history_panel("<b>GEPETTO: </b>Not all families needed are in Trio. Ability will " +
                                                                    "be ignored");
                    }
                } break;
            case Card_Type.BAD_WITCH:
                {
                    if (are_all_families_in_trio(card.families_in_trio_to_activate_ability))
                    {
                        BossCard boss_card = GI.boss.get_a_random_card_from_desk();
                        if (boss_card)
                        {
                            boss_card.turn_off(1);

                            bool swapped = false;
                            if      (boss_card.attack_1 == Attack_Type.HEAL_PLAYER) { boss_card.swap_attack(ref boss_card.attack_1); swapped = true; }
                            else if (boss_card.attack_2 == Attack_Type.HEAL_PLAYER) { boss_card.swap_attack(ref boss_card.attack_2); swapped = true; }

                            string s = "<b>BAD WITCH: </b>A boss card was turned off for 1 turn";
                            if (swapped)
                            {
                                s += " and <b>SWAPPED</b>";
                            }
                            GI.player_hud.add_message_to_history_panel(s);
                        }
                    }
                    else
                    {
                        GI.player_hud.add_message_to_history_panel("<b>BAD WITCH: </b>Not all families needed are in Trio. Ability will " +
                                                                    "be ignored");
                    }
                } break;
            case Card_Type.PUSS_IN_BOOTS:
                {
                    // Swap cards in hand
                    for (int i = 0; i < cards_in_hand.Length; i++)
                    {
                        if (cards_in_hand[i])
                        {
                            cards_in_hand[i].swap_attacks();
                        }
                    }

                    // Swap cards in trio
                    for (int i = 0; i < cards_in_trio.Count; i++)
                    {
                        if (cards_in_trio[i] != card)
                        {
                            cards_in_trio[i].swap_attacks();
                        }
                    }

                    GI.player_hud.add_message_to_history_panel("<b>PUSS IN BOOTS: </b>Cards in hand and trio were <b>SWAPPED</b>");
                } break;
            case Card_Type.LITTLE_RED_RIDING_HOOD:
                {
                    Family_Type family_to_promote = Family_Type.LOTUS;

                    for (int i = 0; i < cards_in_hand.Length; i++)
                    {
                        Card current_card = cards_in_hand[i];
                        if (current_card && current_card.family_type == family_to_promote)
                        {
                            current_card.add_points(4);
                            current_card.play_promote_vfx();
                        }
                    }

                    GI.player_hud.add_message_to_history_panel("<b>LITTLE RED RIDING HOOD: </b>All cards in hand of Family <b>LOTUS</b> " +
                                                               "were <b>PROMOTED</b> by 2 points");
                } break;
            case Card_Type.CINDERELLA:
                {
                    if (!cards_in_trio.Contains(card))
                    {
                        card.add_points_temporarily(8, 3);
                        card.play_promote_vfx();
                        GI.player_hud.add_message_to_history_panel("<b>CINDERELLA: </b><b>PROMOTED</b> by 8 points for 3 turns");
                    }
                    else
                    {
                        GI.player_hud.add_message_to_history_panel("<b>CINDERELLA: </b>Ability isn't activated in trio");
                    }
                } break;
            case Card_Type.BIG_BAD_WOLF:
                {
                    // Demote cards in hand
                    int points_to_improve = 0;
                    for (int i = 0; i < cards_in_hand.Length; i++)
                    {
                        if (cards_in_hand[i])
                        {
                            cards_in_hand[i].remove_points(1);
                            cards_in_hand[i].play_demote_vfx();
                            points_to_improve++;
                        }
                    }

                    // Demote cards in trio
                    for (int i = 0; i < cards_in_trio.Count; i++)
                    {
                        if (cards_in_trio[i] != card)
                        {
                            cards_in_trio[i].remove_points(1);
                            cards_in_trio[i].play_demote_vfx();
                            points_to_improve++;
                        }
                    }

                    card.add_points(points_to_improve);
                    card.play_promote_vfx(); 

                    GI.player_hud.add_message_to_history_panel("<b>BIG BAD WOLF: </b><b>PROMOTED</b> by " + points_to_improve + " points." + 
                                                               " All cards in hand and trio were <b>DEMOTED</b> by 1 point");
                } break;
            case Card_Type.SLEEPING_BEAUTY:
                {
                    if (!cards_in_trio.Contains(card))
                    {
                        card.improve_points_after_a_trio_to_self_demote_after_turn(4);
                        card.play_promote_vfx();
                        GI.player_hud.add_message_to_history_panel("<b>SLEEPING BEAUTY: </b><b>IMPROVED</b> by 4 points until the end of " +
                                                                    "the turn. <b>DEMOTED</b> by 2 points after that");
                    }
                    else
                    {
                        GI.player_hud.add_message_to_history_panel("<b>SLEEPING BEAUTY: </b>Ability isn't activated in trio");
                    }
                } break;
            case Card_Type.PRINCESS_AND_FROG:
                {
                    if (!is_family_type_in_trio(Family_Type.PAW))
                    {
                        for (int i = 0; i < cards_in_trio.Count; i++)
                        {
                            cards_in_trio[i].add_points(2);
                            cards_in_trio[i].play_promote_vfx();
                        }

                        GI.player_hud.add_message_to_history_panel("<b>PRINCESS AND FROG: </b>All cards in trio <b>PROMOTED</b> by " +
                                                                   "2 points");
                    }
                    else
                    {
                        GI.player_hud.add_message_to_history_panel("<b>PRINCESS AND FROG: </b>There is a card of <b>PAW</b> Family " +
                                                                   "in trio. Ability ignored");
                    }
                } break;
            case Card_Type.GRANNY:
                {
                    if (are_all_families_in_trio(card.families_in_trio_to_activate_ability))
                    {
                        for (int i = 0; i < GI.card_system.cards_in_desk.Length; i++)
                        {
                            Card card_in_desk = GI.card_system.cards_in_desk[i];
                            if (card_in_desk)
                            {
                                card_in_desk.add_points(6);
                                  card_in_desk.play_promote_vfx();
                            }
                        }

                        GI.player_hud.add_message_to_history_panel("<b>GRANNY: </b>All cards in desk <b>PROMOTED</b> by 2 points");
                    }
                    else
                    {
                        GI.player_hud.add_message_to_history_panel("<b>GRANNY: </b>Not all families needed are in trio. Ability will " +
                                                                    "be ignored");
                    }
                } break;
            case Card_Type.PINOCCHIO:
                {
                    sabotage_random_boss_ability();
                    GI.player_hud.add_message_to_history_panel("<b>PINOCCHIO: </b>A random boss ability was <b>SABOTAGED</b>");
                } break;
            case Card_Type.HUMAN_FROG:
                {
                    if (are_all_families_in_trio(card.families_in_trio_to_activate_ability))
                    {
                        card.add_points(5);
                        card.play_promote_vfx();
                        GI.player_hud.add_message_to_history_panel("<b>HUMAN FROG: </b><b>PROMOTED</b> by 5 points");
                    }
                    else
                    {
                        if (card_index > 0) { cards_in_trio[card_index - 1].remove_points(5);    cards_in_trio[card_index - 1].play_demote_vfx();}
                        if (card_index < 2) { cards_in_trio[card_index + 1].remove_points(5);    cards_in_trio[card_index + 1].play_demote_vfx();}

                        GI.player_hud.add_message_to_history_panel("<b>HUMAN FROG: </b>Adjacent cards in trio were <b>DEMOTED</b> " +
                                                                    "by 5 points");
                    }
                } break;
            case Card_Type.USELESS_DWARF:
                {
                    // Nothing
                    GI.player_hud.add_message_to_history_panel("<b>USELESS DWARF: </b>Has no ability");
                } break;
            case Card_Type.ANNOYING_DWARF:
                {
                    // Implemented at decrease_actions_remaining()
                    GI.player_hud.add_message_to_history_panel("<b>ANNOYING DWARF: </b>Ability isn't activated in trio");
                }
                break;
            case Card_Type.DIZZINESS:
                {
                    GI.player_hud.add_message_to_history_panel("<b>DIZZINESS: </b>Has no ability");
                    // Nothing
                } break;
            default: Debug.Assert(false, "ability not implemented for " + card.type); break;
        }
    }

    public void update_trio_card_position(Card card) //@VITOR
    {
        int index = cards_in_trio.IndexOf(card);

        //card.transform.position = trio_spawn_points[index].position;
        //card.transform.rotation = trio_spawn_points[index].rotation;
        card.MoveCard(card.transform, trio_spawn_points[index], 1.0f);
    }

    public void init()
    {
        gameObject.SetActive(true);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void start_game()
    {
        // Clears data from previous match
        if (game_started)
        {
            for (int i = 0; i < cards_in_hand.Length; i++)
            {
                if (cards_in_hand[i])
                {
                    cards_in_hand[i].destroy();
                    cards_in_hand[i] = null;
                }
            }
            selected_cards.Clear();

            for (int i = 0; i < cards_in_trio.Count; i++)
            {
                cards_in_trio[i].destroy();
            }
            cards_in_trio.Clear();
        }

        game_started = true;

        cards_in_hand = new Card[MAX_CARDS_IN_HAND];

        camera_start_position = player_camera.transform.position;
        camera_start_rotation = player_camera.transform.rotation;

        gain_tokens_from_three_pigs_interaction_count = MAX_TOKENS_FROM_THREE_PIGS_INTERACTION;
        health = 100;
        previous_health = health;
        GI.player_hud.update_player_health_text();
        applying_trio_card_abilities = false;
    }

    public void start_turn()
    {
        actions_remaining = 2;
        GI.player_hud.update_actions_remaining_text();

        // Promote all UGLY DUCKS once
        bool promoted_an_ugly_duck = false;
        for (int i = 0; i < cards_in_hand.Length; i++)
        {
            Card card = cards_in_hand[i];
            if (card && card.type == Card_Type.UGLY_DUCK && card.promoted_at_start_of_turn_count < 10)
            {
                activate_card_ability(card);
                card.promoted_at_start_of_turn_count++;
                promoted_an_ugly_duck = true;
            }
        }

        // Reset trio data
        cards_in_trio.Clear();
        card_types_in_trio.Clear();
        for (int i = 0; i < families_in_trio.Length; i++)
        {
            families_in_trio[i] = Family_Type.COUNT;
        }
    }

    public void add_health(int amount)
    {
        health += amount;
        GI.player_hud.update_player_health_text();
    }

    public void take_damage(int amount)
    {
        GI.audio_player.play(Audio_Type.PLAYER_TAKE_DAMAGE);
        health -= amount;
        if (health <= 0)
        {
            health = 0;
            lose();
        }
        else if (health <= 30 && previous_health > 30)
        {
            GI.boss.animator.SetTrigger("MockPlayer");
        }

        GI.player_hud.update_player_health_text();
        previous_health = health;
    }

    public void decrease_actions_remaining()
    {
        actions_remaining--;
        maybe_update_turn();

        // Demote Sleeping Beauty once
        if (actions_remaining < 1)
        {
            if (is_card_in_hand(Card_Type.SLEEPING_BEAUTY))
            {
                for (int i = 0; i < cards_in_hand.Length; i++)
                {
                    Card current_card = cards_in_hand[i];
                    if (current_card && current_card.type == Card_Type.SLEEPING_BEAUTY && current_card.has_improved_after_a_trio)
                    {
                        current_card.remove_points(2);
                        current_card.play_demote_vfx();
                        current_card.has_improved_after_a_trio = false;

                        GI.player_hud.add_message_to_history_panel("<b>SLEEPING BEAUTY: </b><b>DEMOTED</b> by 2 points");
                    }
                }
            }

            if (is_card_in_hand(Card_Type.ANNOYING_DWARF))
            {
                take_damage(5);
                GI.player_hud.add_message_to_history_panel("<b>ANNOYING DWARF: </b>Is in hand. Player damaged by 2 points");
            }
        }

        GI.player_hud.update_actions_remaining_text();
    }

    public bool can_update_turn()
    {
        return actions_remaining <= 0 && !applying_trio_card_abilities;
    }

    public void maybe_update_turn()
    {
        if (GI.boss.health <= 0)
        {
            GI.boss.kill_boss();
            return;
        }

        if (can_update_turn())
        {
            GI.card_system.update_turn();
        }
    }

    public bool has_available_space_in_hand()
    {
        for (int i = 0; i < cards_in_hand.Length; i++)
        {
            if (cards_in_hand[i] == null)
            {
                return true;
            }
        }

        return false;
    }

    public bool is_card_in_hand(Card card)
    {
        for (int i = 0; i < cards_in_hand.Length; i++)
        {
            if (cards_in_hand[i] == card)
            {
                return true;
            }
        }

        return false;
    }

    public bool is_card_in_hand(Card_Type type)
    {
        for (int i = 0; i < cards_in_hand.Length; i++)
        {
            Card card = cards_in_hand[i];
            if (card && card.type == type)
            {
                return true;
            }
        }

        return false;
    }

    public void select_card(Card card)
{
    card.select_card.Active();
    selected_cards.Add(card);

    reorder_hand_by_selection();
}

    public void deselect_card(Card card, bool reorder = true)
{
    if (!selected_cards.Contains(card)) return;
    card.select_card.Active();
    selected_cards.Remove(card);
    if (selected_cards.Count == 0) first_selected_hand_index = -1;
    if (reorder) reorder_hand_by_selection();
}

public int remove_card_from_hand(Card card, bool reorder = true)
{
    deselect_card(card, reorder: false);
    card.hide_card_ability_description_canvas();
    for (int i = 0; i < cards_in_hand.Length; i++)
    {
        if (cards_in_hand[i] == card)
        {
            cards_in_hand[i] = null;
            return i;
        }
    }
    return -1;
}

    public void add_card_to_hand(Card card, int index, bool animate = false)
    {
        if (card == null) return;

    if (index < 0 || index >= cards_in_hand.Length)
    {
        Debug.LogError($"[add_card_to_hand] índice inválido {index} para {card.type}");
        // fallback seguro
        index = get_first_available_index_in_hand();
        if (index < 0) return;
    }

    card.add_to_player_hand();
    cards_in_hand[index] = card;

        if (animate)
        {
            card.vfx_steal.pontoB = cards_spawn_points[index];
            card.vfx_steal.Active();
        }
        else
        {
            card.transform.parent   = cards_spawn_points[index];
            card.transform.position = cards_spawn_points[index].position;
            card.transform.rotation = cards_spawn_points[index].rotation;
        }

        if (card.type == Card_Type.CINDERELLA)
        {
            activate_card_ability(card);
        }

        if (card.type == Card_Type.PINOCCHIO && improve_upcoming_pinocchios)
        {
            card.add_points(3);
        }
    }

    public int remove_card_from_hand(Card card)
    {
        deselect_card(card);
        card.hide_card_ability_description_canvas();
        for (int i = 0; i < cards_in_hand.Length; i++)
        {
            if (cards_in_hand[i] == card)
            {
                cards_in_hand[i] = null;
                return i;
            }
        }

        return -1;
    }

    public void enable_memorization_phase_camera_view()
    {
        update_camera_point(2, update_immediately: false);
    }

    public void enable_gameplay_camera_view()
    {
        update_camera_point(1);
    }

    public void pause_game()
    {
        Time.timeScale = 0f;
        game_stopped = true;
    }

    public void unpause_game()
    {
        Time.timeScale = 1f;
        game_stopped = false;
    }

    public void stop_game()
    {
        pause_game();

        GI.player_hud.show_pause();
    }

    public void resume_game()
    {
        unpause_game();

        GI.player_hud.hide_pause();
    }

    public void win()
    {
        game_over = true;
        GI.boss.animator.SetTrigger("Lose");
        show_win_t = 2.3f;
    }

    public void lose()
    {
        game_over = true;
        GI.boss.animator.SetTrigger("Win");
        show_lose_t = 2.3f;
    }
    public void reorder_hand_by_selection()
{
    if (making_trio)
        return;

    int handSize = cards_in_hand.Length;

    // 1. Junta todas as cartas que estão na mão em uma lista (ignorando os nulls/slots vazios)
    List<Card> allCards = new List<Card>();
    for (int i = 0; i < handSize; i++)
    {
        if (cards_in_hand[i] != null)
        {
            allCards.Add(cards_in_hand[i]);
        }
    }

    // 2. Cria a nova ordem da mão
    List<Card> newHandOrder = new List<Card>();

    if (selected_cards.Count > 0)
    {
        // Descobre a posição original da primeira carta selecionada
        if (first_selected_hand_index < 0)
        {
            first_selected_hand_index = get_card_in_hand_index(selected_cards[0]);
        }

        // Impede que o trio ultrapasse os limites da mão
        int startIndex = Mathf.Clamp(first_selected_hand_index, 0, handSize - selected_cards.Count);

        // 3. Pega todas as cartas que NÃO estão selecionadas, na ordem original
        List<Card> unselectedCards = new List<Card>();
        for (int i = 0; i < handSize; i++)
        {
            Card card = cards_in_hand[i];
            if (card != null && !selected_cards.Contains(card))
            {
                unselectedCards.Add(card);
            }
        }

        // 4. Reconstrói a mão:
        // Preenche os espaços antes do trio
        for (int i = 0; i < startIndex; i++)
        {
            if (unselectedCards.Count > 0)
            {
                newHandOrder.Add(unselectedCards[0]);
                unselectedCards.RemoveAt(0);
            }
        }

        // Insere as cartas selecionadas (o trio) juntas
        for (int i = 0; i < selected_cards.Count; i++)
        {
            newHandOrder.Add(selected_cards[i]);
        }

        // Preenche o restante da mão com as cartas não selecionadas que sobraram
        while (unselectedCards.Count > 0)
        {
            newHandOrder.Add(unselectedCards[0]);
            unselectedCards.RemoveAt(0);
        }
    }
    else
    {
        // Se não há nada selecionado, apenas mantém a ordem atual compactada
        newHandOrder = allCards;
        first_selected_hand_index = -1;
    }

    // 5. Aplica a nova ordem no array oficial e move as cartas visualmente
    for (int i = 0; i < handSize; i++)
    {
        if (i < newHandOrder.Count)
        {
            cards_in_hand[i] = newHandOrder[i];
            
            // Anima a carta para o novo slot
            Card card = cards_in_hand[i];
            if (card != null)
            {
                card.MoveCard(card.transform, cards_spawn_points[i], 5f);
            }
        }
        else
        {
            // Preenche o resto do array com null (slots vazios reais no fim da mão)
            cards_in_hand[i] = null;
        }
    }
}
}
