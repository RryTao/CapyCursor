'use strict';

// 从项目根目录执行 node checks/DailyLanguageChecks.cjs。仅使用内存中的示例会话，不访问用户数据。
const daily = require('../engine/capy-daily.cjs');
const assert = require('node:assert/strict');

class Failure extends Error {
    constructor(code, message) { super(message); this.code = code; }
}

async function verify(english) {
    const plan = { id: 'example', botId: 'A', conversationId: 'mine', enabled: true, capyDaily: 'local', prompt: 'My recap' };
    const chat = { id: 'mine', botId: 'A' };
    let row = { ...plan }, sent = 0, written = 0, request, last, response = {};
    const deps = {
        store: {
            routines: { list: async () => [row], save: async value => { written++; last = value; } },
            conversations: { get: async id => id === chat.id ? chat : null }
        },
        clock: { now: () => 1 },
        sendMessage: async (id, text) => {
            sent++;
            assert.equal(id, chat.id);
            assert.equal(text, response.text);
        },
        emit: event => {
            request = event.request;
            if (response.fail) throw new Error('mock');
            if (!response.defer) daily.answer({ request, ...response });
        }
    };
    const run = (changes = {}, trigger = {}) =>
        daily.run(deps, { ...plan, ...changes }, chat, trigger, Failure, english);

    async function rejects(zh, en, changes) {
        await assert.rejects(run(changes), error =>
            error.code === 'E_CONFLICT' && error.message.includes(english ? en : zh));
    }

    await rejects('接收对话', 'destination chat', { botId: 'other' });
    response = { empty: true };
    await rejects('没有可用', 'No selected');
    response = { fail: true };
    await rejects('暂时不可用', 'unavailable');

    // 等待材料时不得重复执行，且同一请求只能接收一次答复。
    response = { defer: true };
    const first = run();
    await rejects('正在准备', 'already');
    assert.equal(daily.answer({ request, empty: true }).accepted, true);
    assert.equal(daily.answer({ request, empty: true }).accepted, false);
    await assert.rejects(first, { code: 'E_CONFLICT' });

    response = { text: 'bad' };
    await rejects('材料无效', 'Invalid report');
    row.enabled = false;
    await rejects('已变化', 'changed');
    row = { ...plan };
    assert.equal(sent, 0);
    assert.equal(written, 0);

    response = { empty: true };
    await run({}, { dueAtMs: 9 });
    assert.equal(sent, 0);
    assert.equal(last.capySkipped, true);
    for (const heading of ['【豚豚 · 日报素材 · 2026-12-28】', '[CapyCursor · Daily sources · 2026-12-28]']) {
        response = { text: plan.prompt + '\n\n' + heading + '\nExample' };
        assert.equal(await run(), chat.id);
    }
    assert.equal(sent, 2);
    assert.equal(written, 3);
}

(async () => {
    await verify(true);
    await verify(false);
    console.log('[PASS] 中英文日报、跨语言材料、重复请求、暂停与空资料');
})().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
