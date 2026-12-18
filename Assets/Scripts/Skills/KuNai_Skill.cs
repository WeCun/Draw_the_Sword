using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>按同一初速度显示瞄准轨迹并在投掷动画的出手帧生成飞刀。</summary>
public class KuNai_Skill : Skill
{
    [SerializeField] private GameObject kunaiPrefab;
    
    [SerializeField] private float kunaiGravity;
    [SerializeField] private Vector2 lanunchForce;
    
    [SerializeField] private int dotsNums;
    [SerializeField] private float spaceBetweenDots;
    [SerializeField] private GameObject dotPrefab;
    [SerializeField] private Transform dotsParent;
    
    public float damageMultiplier;
    public Vector2 kunaiKnockback;
    public float kunaiKnockbackDuration = 0.5f;

    // 与关卡中地面及敌人的碰撞层一致，轨迹不穿过第一个可命中物。
    private const int ObstacleMask = (1 << 6) | (1 << 8);
    private GameObject[] _dots;
    private Vector2 _launchVelocity;
    
    protected override void Start()
    {
        base.Start();
        
        GenerateDots();
    }

    protected override void Update()
    {
        base.Update();
        if (Time.timeScale == 0) return;
        cooldownTimer = Mathf.Max(0, cooldownTimer - Time.deltaTime);

        if (player.stateMachine.currentState == player.aimState) ShowTrajectory();
    }

    /// <summary>用当前准星更新出手方向，轨迹点只显示到可命中位置。</summary>
    public void ShowTrajectory()
    {
        Vector2 origin = dotsParent.position;
        Vector2 direction = ((Vector2)Camera.main.ScreenToWorldPoint(Input.mousePosition) - origin).normalized;
        _launchVelocity = Vector2.Scale(direction, lanunchForce);
        Vector2 previous = origin;
        bool blocked = false;
        for (int i = 0; i < _dots.Length; i++)
        {
            bool visible = !blocked;
            if (_dots[i].activeSelf != visible) _dots[i].SetActive(visible);
            if (blocked) continue;
            float t = (i + 1) * spaceBetweenDots;
            Vector2 point = origin + _launchVelocity * t + 0.5f * Physics2D.gravity * kunaiGravity * t * t;
            RaycastHit2D hit = Physics2D.Linecast(previous, point, ObstacleMask);
            blocked = hit.collider != null;
            _dots[i].transform.position = blocked ? hit.point : point;
            previous = point;
        }
    }

    /// <summary>使用最后一帧瞄准的方向，松开按键后移动鼠标不再改变弹道。</summary>
    public void CreateKuNai()
    {
        if (cooldownTimer > 0 || player.stats.IsDead) return;
        cooldownTimer = cooldown;
        GameObject newKuNai = Instantiate(kunaiPrefab, dotsParent.transform.position, transform.rotation);
        KuNai_Skill_Controller newKuNaiScripts = newKuNai.GetComponent<KuNai_Skill_Controller>();
        
        newKuNaiScripts.SetKuNai(kunaiGravity, _launchVelocity, damageMultiplier, kunaiKnockback, kunaiKnockbackDuration);
    }

    /// <summary>松开瞄准或被打断时收起所有轨迹点。</summary>
    public void HideTrajectory()
    {
        foreach (var dot in _dots) dot.SetActive(false);
    }
    
    private void GenerateDots()
    {
        _dots = new GameObject[dotsNums];
        for (int i = 0; i < dotsNums; i++)
        {
            _dots[i] = Instantiate(dotPrefab, dotsParent.transform.position, Quaternion.identity, dotsParent);
            _dots[i].SetActive(false);
        }
    }
}
