// 048 Block Map Editor + 049 Manual Refinement Protection & AI Merge (browser + Node UMD).
(function (root, factory) {
  const api = factory()
  if (typeof module === 'object' && module.exports) module.exports = api
  else root.RiftBlockEditor = api
})(typeof globalThis !== 'undefined' ? globalThis : this, function () {
  const CELL_CM = 200
  const MAX_UNDO = 80

  function cellKey(gx, gy, layer) {
    return `${gx},${gy},${layer}`
  }

  function normalizeRotation(rot) {
    const r = ((Math.round(Number(rot) || 0) % 360) + 360) % 360
    return Math.round(r / 90) * 90 % 360
  }

  function makeStableId(origin, gx, gy, layer, seq) {
    const px = gx < 0 ? 'm' + Math.abs(gx) : 'p' + gx
    const py = gy < 0 ? 'm' + Math.abs(gy) : 'p' + gy
    return `blk_${origin}_${px}_${py}_L${layer}_${seq}`
  }

  function createBlockEditor(initialState) {
    let blocks = new Map() // key -> block
    let seq = 1
    let undoStack = []
    let redoStack = []
    let pendingProposal = null // { label, incomingBlocks, diff }

    function cloneBlock(b) {
      return {
        blockId: b.blockId,
        gx: b.gx,
        gy: b.gy,
        layer: b.layer,
        rotation: b.rotation,
        assetId: b.assetId,
        label: b.label,
        biome: b.biome,
        kind: b.kind,
        color: b.color,
        origin: b.origin,
        locked: !!b.locked,
        revision: b.revision || 1
      }
    }

    function snapshotState() {
      const list = []
      for (const b of blocks.values()) list.push(cloneBlock(b))
      list.sort((a, b) => a.layer - b.layer || a.gy - b.gy || a.gx - b.gx)
      return { schemaVersion: 1, cellCm: CELL_CM, seq, blocks: list }
    }

    function restoreSnapshot(snap) {
      blocks = new Map()
      seq = Number.isInteger(snap.seq) ? snap.seq : 1
      for (const b of snap.blocks || []) {
        blocks.set(cellKey(b.gx, b.gy, b.layer), cloneBlock(b))
      }
    }

    function pushUndo() {
      undoStack.push(snapshotState())
      if (undoStack.length > MAX_UNDO) undoStack.shift()
      redoStack = []
    }

    if (initialState && Array.isArray(initialState.blocks)) {
      restoreSnapshot(initialState)
    }

    function placeBlock({ gx, gy, layer = 0, rotation = 0, asset, origin = 'manual', locked = false }) {
      if (!Number.isInteger(gx) || !Number.isInteger(gy) || !Number.isInteger(layer) || layer < 0 || layer > 3) {
        return { ok: false, error: '网格坐标或层级越界（允许层 0–3）' }
      }
      if (!asset || typeof asset !== 'object') {
        return { ok: false, error: '未选择有效方块资产' }
      }
      if (asset.placement === '不可用' || asset.availability === 'missing_primary') {
        return { ok: false, error: '该资产缺失主文件（不可用），已拦截防止误放：' + (asset.cnName || asset.id) }
      }
      const key = cellKey(gx, gy, layer)
      const prev = blocks.get(key)
      if (prev && prev.locked && origin === 'ai') {
        return { ok: false, error: '目标地块已人工锁定，拒绝 AI 覆盖：' + prev.blockId }
      }
      pushUndo()
      const blockId = prev ? prev.blockId : makeStableId(origin, gx, gy, layer, seq++)
      const next = {
        blockId,
        gx,
        gy,
        layer,
        rotation: normalizeRotation(rotation),
        assetId: asset.id,
        label: asset.cnName || asset.name || asset.id,
        biome: asset.biome || 'generic',
        kind: asset.kind || 'block',
        color: asset.color || '#6a8274',
        origin,
        locked: prev ? (origin === 'manual' ? prev.locked || !!locked : prev.locked) : !!locked,
        revision: prev ? (prev.revision || 1) + 1 : 1
      }
      blocks.set(key, next)
      return { ok: true, block: cloneBlock(next) }
    }

    function removeBlock(gx, gy, layer = 0, forceUnlock = false) {
      const key = cellKey(gx, gy, layer)
      const existing = blocks.get(key)
      if (!existing) return { ok: false, error: '当前层该格子为空（未触碰相邻层）' }
      if (existing.locked && !forceUnlock) {
        return { ok: false, error: '该地块已锁定，请先解锁再删除：' + existing.label }
      }
      pushUndo()
      blocks.delete(key)
      return { ok: true, removed: cloneBlock(existing) }
    }

    function rotateBlock(gx, gy, layer = 0, deltaDeg = 90) {
      const key = cellKey(gx, gy, layer)
      const existing = blocks.get(key)
      if (!existing) return { ok: false, error: '当前层该格子无方块可旋转' }
      pushUndo()
      existing.rotation = normalizeRotation(existing.rotation + deltaDeg)
      existing.origin = 'manual'
      existing.revision = (existing.revision || 1) + 1
      return { ok: true, block: cloneBlock(existing) }
    }

    function toggleLock(gx, gy, layer = 0, explicitState) {
      const key = cellKey(gx, gy, layer)
      const existing = blocks.get(key)
      if (!existing) return { ok: false, error: '当前层该格子无方块可锁定' }
      pushUndo()
      existing.locked = explicitState === undefined ? !existing.locked : !!explicitState
      existing.origin = 'manual'
      return { ok: true, block: cloneBlock(existing) }
    }

    function lockAllManual() {
      let count = 0
      const hasManualUnlocked = [...blocks.values()].some(b => b.origin === 'manual' && !b.locked)
      if (!hasManualUnlocked) return { ok: true, count: 0 }
      pushUndo()
      for (const b of blocks.values()) {
        if (b.origin === 'manual' && !b.locked) {
          b.locked = true
          count++
        }
      }
      return { ok: true, count }
    }

    function undo() {
      if (!undoStack.length) return { ok: false, error: '没有可撤销的操作' }
      redoStack.push(snapshotState())
      restoreSnapshot(undoStack.pop())
      pendingProposal = null
      return { ok: true, state: snapshotState() }
    }

    function redo() {
      if (!redoStack.length) return { ok: false, error: '没有可重做的操作' }
      undoStack.push(snapshotState())
      restoreSnapshot(redoStack.pop())
      pendingProposal = null
      return { ok: true, state: snapshotState() }
    }

    // 049: AI update preview / cancel / apply (protects locked blocks + undoable, zero side effect on cancel)
    function previewAiUpdate(label, incomingBlocks) {
      if (!Array.isArray(incomingBlocks)) return { ok: false, error: 'AI 提案缺少地块数组' }
      const incomingByKey = new Map()
      let previewSeq = seq
      for (const item of incomingBlocks) {
        if (!item || !Number.isInteger(item.gx) || !Number.isInteger(item.gy)) continue
        const layer = Number.isInteger(item.layer) ? item.layer : 0
        if (layer < 0 || layer > 3) continue
        if (item.placement === '不可用' || item.availability === 'missing_primary') continue
        incomingByKey.set(cellKey(item.gx, item.gy, layer), {
          blockId: item.blockId || makeStableId('ai', item.gx, item.gy, layer, previewSeq++),
          gx: item.gx,
          gy: item.gy,
          layer,
          rotation: normalizeRotation(item.rotation || 0),
          assetId: item.assetId || item.id,
          label: item.label || item.cnName || item.assetId || 'AI 地块',
          biome: item.biome || 'forest',
          kind: item.kind || 'block',
          color: item.color || '#4f8c60',
          origin: 'ai',
          locked: false,
          revision: 1
        })
      }

      const added = []
      const removed = []
      const updated = []
      const conflicts = [] // locked manual blocks preserved against AI overwrite/delete

      for (const [k, cur] of blocks.entries()) {
        const inc = incomingByKey.get(k)
        if (!inc) {
          if (cur.locked) {
            conflicts.push({ kind: 'preserve-locked-vs-delete', key: k, current: cloneBlock(cur), incoming: null })
          } else if (cur.origin === 'ai') {
            removed.push(cloneBlock(cur))
          } else {
            // Unlocked manual refinement is also flagged as conflict unless explicitly replaced
            conflicts.push({ kind: 'preserve-manual-vs-delete', key: k, current: cloneBlock(cur), incoming: null })
          }
        } else {
          if (cur.locked) {
            conflicts.push({ kind: 'preserve-locked-vs-overwrite', key: k, current: cloneBlock(cur), incoming: cloneBlock(inc) })
          } else if (cur.assetId !== inc.assetId || cur.rotation !== inc.rotation) {
            if (cur.origin === 'manual') {
              conflicts.push({ kind: 'manual-vs-ai-overwrite', key: k, current: cloneBlock(cur), incoming: cloneBlock(inc) })
            } else {
              updated.push({ current: cloneBlock(cur), incoming: cloneBlock(inc) })
            }
          }
        }
      }

      for (const [k, inc] of incomingByKey.entries()) {
        if (!blocks.has(k)) added.push(cloneBlock(inc))
      }

      pendingProposal = {
        label: label || 'AI 局部重生成',
        incomingByKey,
        diff: { added, removed, updated, conflicts }
      }
      return { ok: true, label: pendingProposal.label, diff: pendingProposal.diff }
    }

    function cancelAiUpdate() {
      const had = !!pendingProposal
      pendingProposal = null
      return { ok: true, cancelled: had }
    }

    function applyAiUpdate() {
      if (!pendingProposal) return { ok: false, error: '当前没有待应用的 AI 差异预览' }
      pushUndo()
      const { incomingByKey, diff } = pendingProposal
      // Remove obsolete unlocked AI blocks
      for (const r of diff.removed) {
        blocks.delete(cellKey(r.gx, r.gy, r.layer))
      }
      // Update unlocked AI blocks
      for (const u of diff.updated) {
        const key = cellKey(u.current.gx, u.current.gy, u.current.layer)
        const next = cloneBlock(u.incoming)
        next.blockId = u.current.blockId
        next.revision = (u.current.revision || 1) + 1
        blocks.set(key, next)
      }
      // Add new blocks on free cells (never overwrite locked or existing manual cells)
      for (const a of diff.added) {
        const key = cellKey(a.gx, a.gy, a.layer)
        if (!blocks.has(key)) {
          const placed = cloneBlock(a)
          placed.blockId = makeStableId('ai', placed.gx, placed.gy, placed.layer, seq++)
          blocks.set(key, placed)
        }
      }
      const summary = {
        added: diff.added.length,
        removed: diff.removed.length,
        updated: diff.updated.length,
        preservedConflicts: diff.conflicts.length
      }
      pendingProposal = null
      return { ok: true, summary, state: snapshotState() }
    }

    // Export solid layer-0 blocks as RiftLab collision boxes [cx, cy, w, d, h]
    function toCollisionBoxes() {
      const boxes = []
      for (const b of blocks.values()) {
        if (b.layer !== 0) continue
        if (b.kind === 'material') continue
        // Bridges or floor-decor are walkable; architectural/cover blocks block movement
        if (/bridge|桥梁|floor|地板|grass|草地|path|路面/i.test(b.label + ' ' + b.assetId)) continue
        boxes.push([b.gx * CELL_CM, b.gy * CELL_CM, CELL_CM, CELL_CM, 220])
      }
      return boxes
    }

    // Built-in 049 demonstration preset: manual bridge locked + AI regenerates surrounding forest
    function seedBridgeDemo() {
      pushUndo()
      blocks = new Map()
      const bridgeCells = [[-2, 0], [-1, 0], [0, 0], [1, 0], [2, 0]]
      for (const [gx, gy] of bridgeCells) {
        const id = makeStableId('manual', gx, gy, 0, seq++)
        blocks.set(cellKey(gx, gy, 0), {
          blockId: id,
          gx,
          gy,
          layer: 0,
          rotation: 0,
          assetId: 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/SM_FA1_Bridge_Plank',
          label: '手工精修木桥',
          biome: 'forest',
          kind: 'block',
          color: '#c48f52',
          origin: 'manual',
          locked: true,
          revision: 1
        })
      }
      const initialForest = [[-5, -3], [-4, -3], [4, 3], [5, 3]]
      for (const [gx, gy] of initialForest) {
        const id = makeStableId('ai', gx, gy, 0, seq++)
        blocks.set(cellKey(gx, gy, 0), {
          blockId: id,
          gx,
          gy,
          layer: 0,
          rotation: 0,
          assetId: 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Foliage/SM_FA1_OakTree_01',
          label: '森林橡树（旧AI）',
          biome: 'forest',
          kind: 'decor',
          color: '#3f7d4d',
          origin: 'ai',
          locked: false,
          revision: 1
        })
      }
      pendingProposal = null
      return snapshotState()
    }

    function buildForestRegenProposal(variant = 1) {
      const cells = variant % 2 === 1
        ? [[-6, -2], [-5, 3], [-3, -4], [0, 0], [3, -3], [5, 2], [6, -2]]
        : [[-6, 2], [-4, -4], [-1, 0], [2, 4], [4, -2], [6, 3]]
      return cells.map(([gx, gy], idx) => ({
        gx,
        gy,
        layer: 0,
        rotation: (idx * 90) % 360,
        assetId: idx % 2 === 0
          ? 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Foliage/SM_FA1_PineTree_01'
          : 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Rocks/SM_FA1_MossyRock_01',
        label: idx % 2 === 0 ? '森林松树（新AI）' : '苔藓巨石（新AI）',
        biome: 'forest',
        kind: idx % 2 === 0 ? 'decor' : 'block',
        color: idx % 2 === 0 ? '#2f9466' : '#6f7e78'
      }))
    }

    return {
      CELL_CM,
      getState: snapshotState,
      loadState(snap) {
        if (!snap || !Array.isArray(snap.blocks)) return { ok: false, error: '无效的编辑器布局存档' }
        restoreSnapshot(snap)
        undoStack = []
        redoStack = []
        pendingProposal = null
        return { ok: true, count: blocks.size }
      },
      getPendingProposal: () => pendingProposal ? { label: pendingProposal.label, diff: pendingProposal.diff } : null,
      getHistoryCounts: () => ({ undo: undoStack.length, redo: redoStack.length }),
      placeBlock,
      removeBlock,
      rotateBlock,
      toggleLock,
      lockAllManual,
      undo,
      redo,
      previewAiUpdate,
      cancelAiUpdate,
      applyAiUpdate,
      toCollisionBoxes,
      seedBridgeDemo,
      buildForestRegenProposal
    }
  }

  return {
    CELL_CM,
    createBlockEditor
  }
})
