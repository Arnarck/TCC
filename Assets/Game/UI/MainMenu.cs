using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public enum Menu_Type
{
    SPLASH_SCREEN,
    MAIN,
    SETTINGS,
    CREDITS,
    QUIT,

    COUNT,
}

public class MainMenu : MonoBehaviour
{
    public GameObject main_menu;
    public GameObject quit_menu;
    public GameObject settings_menu;
    public GameObject credits_menu;

    [Header("MENU ANIMATION")]
    public AnimationCurve quit_menu_animation_curve;
    public float quit_menu_animation_speed;
    public AnimationCurve panel_to_settings_animation_curve;
    public AnimationCurve file_settings_animation_curve;
    public float archive_animation_speed;
    public RectTransform panel_archive;
    public RectTransform panel_quit;
    public RectTransform panel_quit_main_menu_point;
    public RectTransform panel_quit_quit_menu_point;
    public RectTransform panel_archive_main_menu_point;
    public RectTransform panel_archive_settings_menu_point;
    public RectTransform panel_archive_quit_menu_point;
    public RectTransform[] archives_papers;
    public RectTransform[] archive_papers_end_point_settings_menu;
    public RectTransform[] archive_papers_end_point_main_menu;

    [Header("SETTINGS MENU")]
    public Slider master_volume_slider;
    public Slider sfx_volume_slider;
    public Slider music_volume_slider;

    [Header("INTERNAL")]
    public float archive_animation_t;
    public float file_animation_t;
    public float quit_menu_animation_t;
    public float start_fog_density;
    public Menu_Type next_menu;
    public Menu_Type current_menu;
    public Vector3 panel_archive_start_position;
    public Quaternion panel_archive_start_rotation;
    public Vector3 panel_quit_start_position;
    public Quaternion panel_quit_start_rotation;
    public Vector3[] archives_start_position;
    public Quaternion[] archives_start_rotation;

    [Header("CREDITOS - GRUPOS")]
    public RectTransform grupoCreditosAnimado;
    public RectTransform grupoCreditosAlinhado;
    public RectTransform grupoCreditosFolhaPuxada;
    public RectTransform grupoCreditosFinal;

    [Header("CREDITOS - PECAS ORIGINAIS DO MENU")]
    public GameObject fundoOriginal;
    public GameObject folhaOriginal;
    public GameObject frenteOriginal;

    [Header("CREDITOS - DURACAO")]
    public float tempoGiroCreditos = 0.6f;
    public float tempoPuxarFolha = 0.5f;
    public float tempoDeslizarPasta = 0.6f;

    private bool creditosAnimando;
    private EstadoParteCreditos[] inicioCreditos;
    private GameObject[] objetosOriginaisCreditos;
    private bool[] estadosOriginaisCreditos;

    private struct EstadoParteCreditos
    {
        public Vector3 posicao;
        public Quaternion rotacao;
        public Vector3 escala;
        public Vector2 tamanho;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        Time.timeScale = 1f;
    }

    private void Start()
    {
        next_menu = Menu_Type.COUNT;
        current_menu = Menu_Type.MAIN;
        start_fog_density = RenderSettings.fogDensity;

        master_volume_slider.SetValueWithoutNotify(PlayerPrefs.GetFloat("master_volume"));
        sfx_volume_slider.SetValueWithoutNotify(PlayerPrefs.GetFloat("sfx_volume"));
        music_volume_slider.SetValueWithoutNotify(PlayerPrefs.GetFloat("music_volume"));
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (file_animation_t > 0f)
        {
            if (next_menu == Menu_Type.SETTINGS)
            {
                do_file_animation(archive_papers_end_point_settings_menu, false);
                if (file_animation_t <= 0f)
                {
                    settings_menu.SetActive(true);
                    current_menu = Menu_Type.SETTINGS;
                }
            }
            if (next_menu == Menu_Type.CREDITS)
            {
                do_file_animation(archive_papers_end_point_settings_menu, false);
                if (file_animation_t <= 0f)
                {
                    credits_menu.SetActive(true);
                    current_menu = Menu_Type.CREDITS;
                }
            }
            else if (next_menu == Menu_Type.MAIN)
            {
                do_file_animation(archive_papers_end_point_main_menu, true);
                if (file_animation_t <= 0f)
                {
                    archive_animation_t = 1f;
                }
            }
        }

        if (archive_animation_t > 0f)
        {
            if (next_menu == Menu_Type.SETTINGS || next_menu == Menu_Type.CREDITS)
            {
                do_archive_animation(panel_archive_settings_menu_point, false);
                if (archive_animation_t <= 0f)
                {
                    file_animation_t = 1f;
                }
            }
            else if (next_menu == Menu_Type.MAIN)
            {
                do_archive_animation(panel_archive_main_menu_point, false);
                if (archive_animation_t <= 0f)
                {
                    main_menu.SetActive(true);
                    current_menu = Menu_Type.MAIN;
                }
            }
        }

        if (quit_menu_animation_t > 0f)
        {
            if (next_menu == Menu_Type.QUIT)
            {
                do_quit_animation(panel_archive_quit_menu_point, panel_quit_quit_menu_point);
                if (quit_menu_animation_t <= 0f)
                {
                    quit_menu.SetActive(true);
                    current_menu = Menu_Type.QUIT;
                }
            }
            else if (next_menu == Menu_Type.MAIN)
            {
                do_quit_animation(panel_archive_main_menu_point, panel_quit_main_menu_point, true);
                if (quit_menu_animation_t <= 0f)
                {
                    main_menu.SetActive(true);
                    current_menu = Menu_Type.MAIN;
                }
            }
            
        }
    }

    public void do_quit_animation(RectTransform panel_archive_end_point, RectTransform panel_quit_end_point, bool invert_direction = false)
    {
        quit_menu_animation_t -= Time.deltaTime*quit_menu_animation_speed;
        if (quit_menu_animation_t <= 0f)
        {
            quit_menu_animation_t = 0f;
        }
        
        float animation_t = quit_menu_animation_curve.Evaluate(1f - quit_menu_animation_t);

        panel_archive.position = Vector3.Lerp(panel_archive_start_position, panel_archive_end_point.position, animation_t);
        panel_archive.rotation = Quaternion.Slerp(panel_archive_start_rotation, panel_archive_end_point.rotation, animation_t);

        panel_quit.position = Vector3.Lerp(panel_quit_start_position, panel_quit_end_point.position,  animation_t);
        panel_quit.rotation = Quaternion.Slerp(panel_quit_start_rotation, panel_quit_end_point.rotation, animation_t);

        if (invert_direction)
        {
            RenderSettings.fogDensity = Mathf.Lerp(1f, start_fog_density, animation_t);
        }
        else
        {
            RenderSettings.fogDensity = Mathf.Lerp(start_fog_density, 1f, animation_t);
        }
    }

    public void do_file_animation(Transform[] end_point, bool invert_direction)
    {
        file_animation_t -= Time.deltaTime*archive_animation_speed;
        if (file_animation_t <= 0f)
        {
            file_animation_t = 0f;
        }

        float animation_t = file_animation_t;
        if (!invert_direction)
        {
            animation_t = 1f - animation_t;
        }

        for (int i = 0; i < archives_papers.Length; i++)
        {
            archives_papers[i].position = Vector3.Lerp(archives_start_position[i],
                                                       end_point[i].position,
                                                       file_settings_animation_curve.Evaluate(animation_t));

            archives_papers[i].rotation = Quaternion.Slerp(archives_start_rotation[i],
                                                           end_point[i].rotation,
                                                           file_settings_animation_curve.Evaluate(animation_t));
        }
    }

    public void do_archive_animation(Transform end_point, bool invert_animation)
    {
        archive_animation_t -= Time.deltaTime*archive_animation_speed;
        if (archive_animation_t <= 0f)
        {
            archive_animation_t = 0f;
        }

        float animation_t = archive_animation_t;
        if (invert_animation)
        {
            animation_t = 1f - animation_t;
        }

        panel_archive.position = Vector3.Lerp(panel_archive_start_position,
                                              end_point.position,
                                              panel_to_settings_animation_curve.Evaluate(1f - animation_t));
        panel_archive.rotation = Quaternion.Slerp(panel_archive_start_rotation,
                                                  end_point.rotation,
                                                  panel_to_settings_animation_curve.Evaluate(1f - animation_t));

        if (archive_animation_t <= 0f)
        {
            for (int i = 0; i < archives_papers.Length; i++)
            {
                archives_start_position[i] = archives_papers[i].position;
                archives_start_rotation[i] = archives_papers[i].rotation;
            }
        }
    }

    public void go_to_settings_menu()
    {
        main_menu.SetActive(false);

        next_menu = Menu_Type.SETTINGS;
        archive_animation_t = 1f;
        panel_archive_start_position = panel_archive.position;
        panel_archive_start_rotation = panel_archive.rotation;
    }

    public void go_to_credits_menu()
    {
        if (creditosAnimando || current_menu != Menu_Type.MAIN)
            return;

        // Não inicia créditos no meio de outra transição.
        if (archive_animation_t > 0f
            || file_animation_t > 0f
            || quit_menu_animation_t > 0f)
            return;

        if (!conferir_creditos())
            return;

        creditosAnimando = true;
        current_menu = Menu_Type.CREDITS;

        // Não aciona a animação compartilhada com Settings.
        next_menu = Menu_Type.COUNT;

        inicioCreditos = capturar_partes_creditos(grupoCreditosAnimado);

        objetosOriginaisCreditos = new GameObject[]
        {
        main_menu,
        fundoOriginal,
        folhaOriginal,
        frenteOriginal
        };

        estadosOriginaisCreditos =
            new bool[objetosOriginaisCreditos.Length];

        // Guarda os estados antes de esconder qualquer objeto.
        for (int i = 0; i < objetosOriginaisCreditos.Length; i++)
        {
            estadosOriginaisCreditos[i] =
                objetosOriginaisCreditos[i].activeSelf;
        }

        foreach (GameObject objeto in objetosOriginaisCreditos)
            objeto.SetActive(false);

        credits_menu.SetActive(false);
        grupoCreditosAnimado.gameObject.SetActive(true);

        StartCoroutine(abrir_creditos_animados());
    }

    public void go_to_quit_menu()
    {
        main_menu.SetActive(false);
        next_menu = Menu_Type.QUIT;
        
        quit_menu_animation_t = 1f;
        panel_archive_start_position = panel_archive.position;
        panel_archive_start_rotation = panel_archive.rotation;

        panel_quit_start_position = panel_quit.position;
        panel_quit_start_rotation = panel_quit.rotation;
    }

    public void go_to_main_menu()
    {
        if (creditosAnimando)
            return;

        if (current_menu == Menu_Type.CREDITS)
        {
            creditosAnimando = true;
            credits_menu.SetActive(false);

            StartCoroutine(fechar_creditos_animados());
            return;
        }

        quit_menu.SetActive(false);
        settings_menu.SetActive(false);
        credits_menu.SetActive(false);

        next_menu = Menu_Type.MAIN;

        if (current_menu == Menu_Type.SETTINGS || current_menu == Menu_Type.CREDITS)
        {
            file_animation_t = 1f;
        }
        else if (current_menu == Menu_Type.QUIT)
        {
            quit_menu_animation_t = 1f;
            panel_quit_start_position = panel_quit.position;
            panel_quit_start_rotation = panel_quit.rotation;
        }

        panel_archive_start_position = panel_archive.position;
        panel_archive_start_rotation = panel_archive.rotation;
    }

    private bool conferir_creditos()
    {
        RectTransform[] grupos =
        {
        grupoCreditosAnimado,
        grupoCreditosAlinhado,
        grupoCreditosFolhaPuxada,
        grupoCreditosFinal
    };

        foreach (RectTransform grupo in grupos)
        {
            if (grupo == null || grupo.childCount != 3)
            {
                Debug.LogError(
                    "Créditos: cada grupo precisa ter exatamente " +
                    "3 filhos diretos: fundo, folha e frente.",
                    this
                );
                return false;
            }

            for (int i = 0; i < 3; i++)
            {
                if (!(grupo.GetChild(i) is RectTransform))
                {
                    Debug.LogError(
                        "Créditos: as três partes precisam ter RectTransform.",
                        this
                    );
                    return false;
                }
            }
        }

        GameObject[] originais =
        {
        main_menu, fundoOriginal, folhaOriginal, frenteOriginal
    };

        foreach (GameObject objeto in originais)
        {
            if (objeto == null)
            {
                Debug.LogError(
                    "Preencha as peças originais dos créditos e Main Menu.",
                    this
                );
                return false;
            }

            if (grupoCreditosAnimado.IsChildOf(objeto.transform)
                || transform.IsChildOf(objeto.transform))
            {
                Debug.LogError(
                    "Não use o Canvas nem um objeto pai da animação " +
                    "ou do script nos campos das peças originais.",
                    this
                );
                return false;
            }
        }

        if (credits_menu == null
            || !credits_menu.transform.IsChildOf(
                grupoCreditosAnimado.GetChild(1))
            || credits_menu.transform == grupoCreditosAnimado.GetChild(1))
        {
            Debug.LogError(
                "Credits Menu deve apontar para o objeto Credits " +
                "dentro da folha nova, não para a folha inteira.",
                this
            );
            return false;
        }

        return true;
    }

    private IEnumerator abrir_creditos_animados()
    {
        yield return mover_partes_creditos(
            capturar_partes_creditos(grupoCreditosAlinhado),
            tempoGiroCreditos
        );

        yield return mover_partes_creditos(
            capturar_partes_creditos(grupoCreditosFolhaPuxada),
            tempoPuxarFolha
        );

        yield return mover_partes_creditos(
            capturar_partes_creditos(grupoCreditosFinal),
            tempoDeslizarPasta
        );

        credits_menu.SetActive(true);
        creditosAnimando = false;
    }

    private IEnumerator fechar_creditos_animados()
    {
        yield return mover_partes_creditos(
            capturar_partes_creditos(grupoCreditosFolhaPuxada),
            tempoDeslizarPasta
        );

        yield return mover_partes_creditos(
            capturar_partes_creditos(grupoCreditosAlinhado),
            tempoPuxarFolha
        );

        yield return mover_partes_creditos(
            inicioCreditos,
            tempoGiroCreditos
        );

        grupoCreditosAnimado.gameObject.SetActive(false);

        for (int i = 0; i < objetosOriginaisCreditos.Length; i++)
        {
            objetosOriginaisCreditos[i].SetActive(
                estadosOriginaisCreditos[i]
            );
        }

        current_menu = Menu_Type.MAIN;
        next_menu = Menu_Type.COUNT;
        creditosAnimando = false;
    }

    private EstadoParteCreditos[] capturar_partes_creditos(
    RectTransform grupo)
    {
        EstadoParteCreditos[] estados = new EstadoParteCreditos[3];

        for (int i = 0; i < 3; i++)
        {
            RectTransform referencia =
                (RectTransform)grupo.GetChild(i);

            RectTransform parteAnimada =
                (RectTransform)grupoCreditosAnimado.GetChild(i);

            Transform paiAnimado = parteAnimada.parent;

            Vector3 escalaPai = paiAnimado.lossyScale;
            Vector3 escalaReferencia = referencia.lossyScale;

            Vector3 escalaCorrigida = new Vector3(
                escalaReferencia.x / escalaPai.x,
                escalaReferencia.y / escalaPai.y,
                escalaReferencia.z / escalaPai.z
            );

            // Compensa também diferenças nas âncoras da parte animada.
            Vector2 tamanhoPai = Vector2.zero;

            if (paiAnimado is RectTransform rectPai)
                tamanhoPai = rectPai.rect.size;

            Vector2 espacoDasAncoras = Vector2.Scale(
                tamanhoPai,
                parteAnimada.anchorMax - parteAnimada.anchorMin
            );

            estados[i] = new EstadoParteCreditos
            {
                posicao = paiAnimado.InverseTransformPoint(
                    referencia.position
                ),

                rotacao = Quaternion.Inverse(paiAnimado.rotation)
                    * referencia.rotation,

                escala = escalaCorrigida,

                tamanho = referencia.rect.size - espacoDasAncoras
            };
        }

        return estados;
    }

    private IEnumerator mover_partes_creditos(
        EstadoParteCreditos[] destino,
        float duracao)
    {
        EstadoParteCreditos[] origem =
            capturar_partes_creditos(grupoCreditosAnimado);

        float tempo = 0f;
        duracao = Mathf.Max(0.01f, duracao);

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;

            float t = Mathf.SmoothStep(
                0f, 1f, Mathf.Clamp01(tempo / duracao)
            );

            aplicar_posicoes_creditos(origem, destino, t);
            yield return null;
        }

        aplicar_posicoes_creditos(origem, destino, 1f);
    }

    private void aplicar_posicoes_creditos(
        EstadoParteCreditos[] origem,
        EstadoParteCreditos[] destino,
        float t)
    {
        for (int i = 0; i < 3; i++)
        {
            RectTransform parte =
                (RectTransform)grupoCreditosAnimado.GetChild(i);

            parte.localPosition = Vector3.Lerp(
                origem[i].posicao, destino[i].posicao, t
            );

            parte.localRotation = Quaternion.Slerp(
                origem[i].rotacao, destino[i].rotacao, t
            );

            parte.localScale = Vector3.Lerp(
                origem[i].escala, destino[i].escala, t
            );

            parte.sizeDelta = Vector2.Lerp(
                origem[i].tamanho, destino[i].tamanho, t
            );
        }
    }

    public void LoadGame()
    {
        SceneManager.LoadScene(1);
    }
    public void QuitGame()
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

public void update_master_volume()
{
    PlayerPrefs.SetFloat("master_volume", master_volume_slider.value);
    GI.audio_player.update_volumes();
}

public void update_sfx_volume()
{
    PlayerPrefs.SetFloat("sfx_volume", sfx_volume_slider.value);
    GI.audio_player.update_volumes();
}

public void update_music_volume()
{
    PlayerPrefs.SetFloat("music_volume", music_volume_slider.value);
    GI.audio_player.update_volumes();
}


}
