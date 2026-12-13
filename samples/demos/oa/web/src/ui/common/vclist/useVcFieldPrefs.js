/**
 * vclist 列显隐 / 顺序偏好：合并模板默认序、localStorage 读写。
 * 有 widthKeep 时持久化；无则仅由调用方保存在会话状态中。
 */
import { Fragment, Comment, Text, isVNode } from 'vue'
import { useUserInfo } from '@/stores/userInfo'

/** 解开 Fragment，去掉注释与空白文本 */
export function flattenVNodes(nodes) {
    const out = []
    if (nodes == null) return out
    const list = Array.isArray(nodes) ? nodes : [nodes]
    for (let i = 0; i < list.length; i++) {
        const n = list[i]
        if (!n || !isVNode(n)) continue
        if (n.type === Comment) continue
        if (n.type === Text) {
            const t = typeof n.children === 'string' ? n.children.trim() : ''
            if (!t) continue
            continue
        }
        if (n.type === Fragment) {
            out.push(...flattenVNodes(n.children))
        } else {
            out.push(n)
        }
    }
    return out
}

export function getVNodeCompName(vn) {
    const t = vn && vn.type
    if (!t || typeof t === 'string' || typeof t === 'number') return ''
    return t.name || t.__name || ''
}

/** vccol / vccolgroup 的稳定 key；分组无 field 时用 caption */
export function getColVNodeKey(vn) {
    if (!vn) return ''
    const props = vn.props || {}
    const name = getVNodeCompName(vn)
    if (name === 'vccolgroup') {
        const cap = props.caption || props.label || ''
        return `__group:${cap}`
    }
    if (name === 'vccol' || props.field) {
        return props.field || ''
    }
    return ''
}

export function isColVNode(vn) {
    const name = getVNodeCompName(vn)
    return name === 'vccol' || name === 'vccolgroup' || !!(vn?.props && vn.props.field)
}

export function getColVNodeCaption(vn, fieldMap) {
    const props = vn?.props || {}
    const key = getColVNodeKey(vn)
    if (props.caption) return props.caption
    if (props.label) return props.label
    if (key && fieldMap && fieldMap[key]?.caption) return fieldMap[key].caption
    if (key && key.indexOf('__group:') === 0) return key.slice(8) || '分组'
    return key
}

export function isFieldLocked(field) {
    return !field || field === 'op'
}

export function getFieldPrefsAccount() {
    try {
        const { userInfos } = useUserInfo()
        return userInfos?.account || 'anon'
    } catch (e) {
        return 'anon'
    }
}

export function fieldPrefsStorageKey(widthKeep, account) {
    if (!widthKeep) return null
    const acc = account || getFieldPrefsAccount()
    return `${acc}_vclist_fields_${widthKeep}`
}

export function loadFieldPrefs(storageKey) {
    if (!storageKey) return null
    try {
        const raw = localStorage.getItem(storageKey)
        if (!raw) return null
        const obj = JSON.parse(raw)
        return {
            order: Array.isArray(obj.order) ? obj.order.filter((k) => typeof k === 'string') : [],
            visible:
                obj.visible && typeof obj.visible === 'object' && !Array.isArray(obj.visible)
                    ? obj.visible
                    : {},
        }
    } catch (e) {
        return null
    }
}

export function saveFieldPrefs(storageKey, prefs) {
    if (!storageKey || !prefs) return
    try {
        localStorage.setItem(
            storageKey,
            JSON.stringify({
                order: Array.isArray(prefs.order) ? prefs.order : [],
                visible: prefs.visible && typeof prefs.visible === 'object' ? prefs.visible : {},
            })
        )
    } catch (e) {
        /* noop */
    }
}

/**
 * 将模板默认 field 列表与已存偏好合并。
 * - 顺序：已存有效 field 在前，模板新增追加末尾；已失效 field 丢弃
 * - 显隐：锁定列强制 true；其余沿用已存，缺省 true
 */
export function mergeFieldPrefs(defaultKeys, saved) {
    const keys = Array.isArray(defaultKeys)
        ? defaultKeys.filter((k) => typeof k === 'string' && k !== '')
        : []
    const keySet = new Set(keys)
    const order = []
    const seen = new Set()

    const savedOrder = saved?.order || []
    for (let i = 0; i < savedOrder.length; i++) {
        const k = savedOrder[i]
        if (keySet.has(k) && !seen.has(k)) {
            order.push(k)
            seen.add(k)
        }
    }
    for (let i = 0; i < keys.length; i++) {
        const k = keys[i]
        if (!seen.has(k)) {
            order.push(k)
            seen.add(k)
        }
    }

    const visible = {}
    const savedVisible = saved?.visible || {}
    for (let i = 0; i < keys.length; i++) {
        const k = keys[i]
        if (isFieldLocked(k)) {
            visible[k] = true
        } else if (Object.prototype.hasOwnProperty.call(savedVisible, k)) {
            visible[k] = !!savedVisible[k]
        } else {
            visible[k] = true
        }
    }

    return { order, visible }
}
