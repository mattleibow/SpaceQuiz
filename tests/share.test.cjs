const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { test } = require("node:test");
const vm = require("node:vm");
const path = require("node:path");

const script = readFileSync(path.join(__dirname, "../wwwroot/js/share.js"), "utf8");

function createShare(navigator) {
    const context = { window: {}, navigator };
    vm.runInNewContext(script, context);
    return context.window.spaceQuiz.share;
}

test("uses native sharing when available", async () => {
    let shared;
    const share = createShare({
        share: async data => { shared = data.text; },
        clipboard: { writeText: () => { throw new Error("should not copy"); } }
    });

    assert.equal(await share("results"), "shared");
    assert.equal(shared, "results");
});

test("treats a dismissed native share sheet as cancellation", async () => {
    const share = createShare({
        share: async () => { throw Object.assign(new Error("dismissed"), { name: "AbortError" }); }
    });

    assert.equal(await share("results"), "cancelled");
});

test("copies results when native sharing is unavailable", async () => {
    let copied;
    const share = createShare({
        clipboard: { writeText: async text => { copied = text; } }
    });

    assert.equal(await share("results"), "copied");
    assert.equal(copied, "results");
});

test("surfaces share and clipboard failures", async () => {
    const failedShare = createShare({ share: async () => { throw new Error("share failed"); } });
    const failedCopy = createShare({ clipboard: { writeText: async () => { throw new Error("copy failed"); } } });
    const unavailable = createShare({});

    await assert.rejects(failedShare("results"), /share failed/);
    await assert.rejects(failedCopy("results"), /copy failed/);
    await assert.rejects(unavailable("results"), /Clipboard is not available/);
});
