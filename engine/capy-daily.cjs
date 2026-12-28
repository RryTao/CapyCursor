'use strict';

// 仅「日报素材」计划执行时加载。走引擎原有的会话、事件和无人值守发送路径。
// 不访问资料目录、外部地址或系统剪贴板。每次请求最多交付一次，失败时不给模型发送空模板。
const { randomUUID } = require('node:crypto');
const pending = new Map();
const running = new Set();

function ask(deps, plan, trigger, english) {
    const request = randomUUID();
    return new Promise(resolve => {
        const finish = value => {
            clearTimeout(timeout);
            pending.delete(request);
            resolve(value);
        };
        const timeout = setTimeout(() => finish({ reason: english ? 'Skipped. Could not reach the local Inbox.' : '未连接到本机收集箱，已跳过执行' }), 9000);
        pending.set(request, finish);
        try {
            deps.emit({
                type: 'routine.capySource', request, routineId: plan.id, botId: plan.botId,
                conversationId: plan.conversationId, dueAt: trigger.dueAtMs || 0
            });
        } catch {
            finish({ reason: english ? 'Local notes are temporarily unavailable.' : '本机材料暂时不可用' });
        }
    });
}

exports.answer = data => {
    if (data?.probe === true) return { version: 1 };
    const finish = pending.get(data?.request);
    if (!finish) return { accepted: false };
    finish(data);
    return { accepted: true };
};

exports.run = async (deps, plan, conversation, trigger, Fault, english = false) => {
    const fail = reason => { throw new Fault('E_CONFLICT', reason); };
    const cid = plan.conversationId;
    const current = async () => {
        const row = (await deps.store.routines.list()).find(r => r.id === plan.id);
        const chat = await deps.store.conversations.get(cid);
        if (!row || row.capyDaily !== plan.capyDaily || row.botId !== plan.botId ||
            row.conversationId !== cid || row.enabled !== plan.enabled || row.lastRunAt !== plan.lastRunAt ||
            !chat || chat.archived || chat.botId !== plan.botId) fail(english ? 'The schedule or chat changed. Refresh and check it again.' : '日报计划或接收对话已变化，请刷新后核对');
        return row;
    };
    if (!cid || conversation?.id !== cid || conversation.archived || conversation.botId !== plan.botId ||
        plan.taskId || plan.asTask || plan.watchFolder || plan.everyMinutes || plan.eventTool) fail(english ? 'Select the destination chat for this report again.' : '请重新选择日报的接收对话');
    if (running.has(plan.id)) fail(english ? 'This report is already in progress.' : '这份日报正在准备中');
    running.add(plan.id);
    try {
        const response = await ask(deps, plan, trigger, english);
        if (response.reason) fail(response.reason);
        const empty = response.empty === true;
        if (empty && !trigger.dueAtMs) fail(english ? 'No selected material for this date. Report skipped.' : '没有可用的日报素材，已跳过执行');
        await current();
        if (!empty) {
            const message = response.text;
            if (typeof message !== 'string' || message.length > 16000 ||
                (!message.startsWith(plan.prompt.trim() + '\n\n【豚豚 · 日报素材 · ') &&
                 !message.startsWith(plan.prompt.trim() + '\n\n[CapyCursor · Daily sources · '))) fail(english ? 'Invalid report data. Report skipped.' : '日报材料无效，未执行');
            await deps.sendMessage(cid, message);
        }
        // 读取材料期间用户可能暂停或删除了计划，避免用旧副本覆盖更改。
        const row = await current();
        await deps.store.routines.save({
            ...row, lastRunAt: new Date(deps.clock.now()).toISOString(),
            lastRunCaughtUp: trigger.caughtUp || undefined, capySkipped: empty || undefined
        });
        return empty ? null : cid;
    } finally {
        running.delete(plan.id);
    }
};
