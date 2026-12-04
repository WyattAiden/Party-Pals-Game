using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerHUD : MonoBehaviour
{
    [SerializeField] private HealthPanel[] panels;
    [SerializeField] private CanvasGroup[] panelGroups;
    [SerializeField] private float fadeAlpha = 0.4f;
    [SerializeField] private float fadeSpeed = 5f;

    private List<Transform> players = new List<Transform>();

    private void Awake()
    {
        foreach (var panel in panels)
        {
            panel.gameObject.SetActive(false);
        }

    }

    private void OnEnable()
    {
        PlayerInputManagerV2.OnPlayerJoined += OnPlayerJoined;
    }

    private void OnDisable()
    {
        PlayerInputManagerV2.OnPlayerJoined -= OnPlayerJoined;
    }

    private void OnPlayerJoined(PlayerInput playerInput)
    {
        int index = GameSettings.Players.FindIndex(p => p.device == playerInput.devices[0]);
        if (index >= 0 && index < panels.Length)
        {
            var panel = panels[index];
            panel.gameObject.SetActive(true);
            panel.Setup(playerInput.GetComponent<Health>(), GameSettings.GetColors(index), index + 1);
            panel.GetComponent<AmmoDisplay>().Setup(playerInput.GetComponent<PlayerWeaponHandler>());
            var defensiveDisplay = panel.GetComponent<DefensiveDisplay>();
            if (defensiveDisplay != null) defensiveDisplay.Setup(playerInput.GetComponent<PlayerDefensiveHandler>());
            players.Add(playerInput.transform);
        }
    }
    private void Update()
    {
        for (int p = 0; p < panels.Length; p++)
        {
            if (panels[p].gameObject == null || !panels[p].gameObject.activeSelf) continue;
            bool covered = false;
            for (int o = 0; o < players.Count; o++)
            {
                if (players[o] == null) continue;
                Vector3 screen = Camera.main.WorldToScreenPoint(players[o].position + Vector3.up);
                if (RectTransformUtility.RectangleContainsScreenPoint(panels[p].transform as RectTransform, screen))
                {
                    covered = true;
                    break;
                }
            }
            float target = covered ? fadeAlpha : 1f;

            panelGroups[p].alpha = Mathf.MoveTowards(panelGroups[p].alpha, target, fadeSpeed * Time.deltaTime);

        }
    }

}
