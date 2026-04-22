using UnityEngine;
using System.Collections;

public class PlayerController : MonoBehaviour
{
    [Header("状态控制")]
    public bool canMove = false;
    public bool isMoving { get; set; }

    private LevelManager levelManager;
    private LevelSettings levelSettings;

    private void Start()
    {
        // 自动找场景里的LevelManager
        levelManager = FindObjectOfType<LevelManager>();
        // 自动找配置表
        if (levelManager != null)
        {
            levelSettings = levelManager.levelSettings;
        }

        if (levelManager == null)
        {
            Debug.LogError("【PlayerController】错误：找不到LevelManager！");
        }
    }

    private void Update()
    {
        if (!canMove || isMoving) return;
        if (levelManager == null) return;

        // 从配置表读取按键，没有配置表就用默认值
        KeyCode undoKey = levelSettings != null ? levelSettings.undoKey : KeyCode.Z;

        Vector2 inputDir = Vector2.zero;
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) inputDir = Vector2.up;
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) inputDir = Vector2.down;
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) inputDir = Vector2.left;
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) inputDir = Vector2.right;

        // 撤销功能
        if (Input.GetKeyDown(undoKey))
        {
            levelManager.UndoStep();
            return;
        }

        if (inputDir != Vector2.zero)
        {
            StartCoroutine(TryMoveCoroutine(inputDir));
        }
    }


    private IEnumerator TryMoveCoroutine(Vector2 dir)
    {
        isMoving = true;
        Vector2 startPos = transform.position;
        Vector2 targetPos = startPos + dir;

        // 玩家的目标点超出关卡边界，直接不让移动
        if (!levelManager.IsPositionInLevelBounds(targetPos))
        {
            Debug.Log("【PlayerController】移动被阻止：超出关卡边界！");
            isMoving = false;
            yield break;
        }

        // 从配置表读取移动速度，没有就用默认0.2秒
        float moveDuration = levelSettings != null ? levelSettings.moveDuration : 0.2f;

        // 层级碰撞检测
        int wallMask = 1 << LayerMask.NameToLayer("Wall");
        int boxMask = 1 << LayerMask.NameToLayer("Box");
        int checkMask = wallMask | boxMask;

        Collider2D hitCollider = Physics2D.OverlapCircle(targetPos, 0.1f, checkMask);

        // 无障碍物，直接移动
        if (hitCollider == null)
        {
            yield return StartCoroutine(SmoothMoveCoroutine(transform, startPos, targetPos, moveDuration));
            levelManager.RecordStep();
            isMoving = false;
            yield break;
        }

        // 撞到墙，不能移动
        if (hitCollider.gameObject.layer == LayerMask.NameToLayer("Wall"))
        {
            isMoving = false;
            yield break;
        }

        // 撞到箱子，尝试推箱子
        if (hitCollider.gameObject.layer == LayerMask.NameToLayer("Box"))
        {
            Transform boxTrans = hitCollider.transform;
            Vector2 boxStartPos = boxTrans.position;
            Vector2 boxTargetPos = boxStartPos + dir;

            //箱子的目标点超出关卡边界，直接不让推
            if (!levelManager.IsPositionInLevelBounds(boxTargetPos))
            {
                Debug.Log("【PlayerController】推箱子被阻止：箱子会超出关卡边界！");
                isMoving = false;
                yield break;
            }

            // 箱子前面有障碍物，不能推
            Collider2D boxHit = Physics2D.OverlapCircle(boxTargetPos, 0.1f, checkMask);
            if (boxHit != null)
            {
                isMoving = false;
                yield break;
            }

            // 玩家和箱子同步移动
            Coroutine playerMove = StartCoroutine(SmoothMoveCoroutine(transform, startPos, targetPos, moveDuration));
            Coroutine boxMove = StartCoroutine(SmoothMoveCoroutine(boxTrans, boxStartPos, boxTargetPos, moveDuration));
            yield return playerMove;
            yield return boxMove;

            levelManager.RecordStep();
            levelManager.CheckWin();
        }

        isMoving = false;
    }

    
    private IEnumerator SmoothMoveCoroutine(Transform target, Vector2 startPos, Vector2 endPos, float duration)
    {
        float timeElapsed = 0;
        while (timeElapsed < duration)
        {
            target.position = Vector2.Lerp(startPos, endPos, timeElapsed / duration);
            timeElapsed += Time.deltaTime;
            yield return null;
        }
        target.position = endPos;
    }

    // 物体被回收/销毁时，强制重置状态
    private void OnDisable()
    {
        canMove = false;
        isMoving = false;
    }
}