import { expect, test, type Locator, type Page, type Route } from "@playwright/test";
import { createQuestionAudio } from "../../fixtures/question-audio";

const fixturePage = "/tests/question-renderer/index.html";
const audioPaths = {
  listening: "/tests/question-renderer/question-listening.wav",
  speaker: "/tests/question-renderer/question-speaker-check.wav",
  alternate: "/tests/question-renderer/question-listening-alt.wav",
};

type PlaybackEvent = { source: string; player: HTMLAudioElement };

declare global {
  interface Window {
    questionFixturePlayback: PlaybackEvent[];
  }
}

function question(page: Page, name: string) {
  return page.getByRole("region", { name, exact: true });
}

function draft(region: Locator) {
  return region.getByTestId("draft");
}

async function observeNativePlayback(page: Page) {
  await page.addInitScript(() => {
    window.questionFixturePlayback = [];
    window.Audio = new Proxy(window.Audio, {
      construct(target, args) {
        const player = Reflect.construct(target, args) as HTMLAudioElement;
        player.addEventListener("playing", () => {
          window.questionFixturePlayback.push({
            source: new URL(player.currentSrc).pathname,
            player,
          });
        });
        return player;
      },
    });
  });
}

function playbackState(page: Page, source: string) {
  return page.evaluate((path) => {
    const played = window.questionFixturePlayback.find(
      (event) => event.source === path,
    );
    return played
      ? {
          paused: played.player.paused,
          hasSource: played.player.hasAttribute("src"),
        }
      : null;
  }, source);
}

test("choice markup is inert and duplicate instances have distinct keyboard controls", async ({
  page,
}) => {
  await page.goto(fixturePage);
  const first = question(page, "Choice question");
  const duplicate = question(page, "Duplicate choice question");
  const prompt = "Which word matches <strong>fruit</strong>?";
  const firstBridge = first.getByRole("radio", { name: "Bridge" });
  const duplicateBridge = duplicate.getByRole("radio", { name: "Bridge" });
  const heading = first.getByRole("heading", { name: prompt, exact: true });

  await expect(heading).toBeVisible();
  await expect(heading.locator("strong")).toHaveCount(0);
  await expect(first.getByRole("radiogroup", { name: prompt })).toBeVisible();
  const firstId = await firstBridge.getAttribute("id");
  const duplicateId = await duplicateBridge.getAttribute("id");
  expect(firstId).toBeTruthy();
  expect(duplicateId).toBeTruthy();
  expect(firstId).not.toBe(duplicateId);

  await page.keyboard.press("Tab");
  await expect(firstBridge).toBeFocused();
  await page.keyboard.press("Space");
  await expect(firstBridge).toBeChecked();
  await page.keyboard.press("ArrowDown");
  const firstApple = first.getByRole("radio", { name: "Apple" });
  await expect(firstApple).toBeFocused();
  await expect(firstApple).toBeChecked();
  await expect(draft(first)).toHaveText('{"kind":"choice","optionId":17}');
  await expect(draft(duplicate)).toHaveText("null");
  await expect(duplicateBridge).not.toBeChecked();

  await page.keyboard.press("Tab");
  await expect(duplicateBridge).toBeFocused();
  await page.keyboard.press("Space");
  await expect(draft(duplicate)).toHaveText('{"kind":"choice","optionId":42}');
  await expect(draft(first)).toHaveText('{"kind":"choice","optionId":17}');

  await first.getByText("Book", { exact: true }).click();
  await expect(first.getByRole("radio", { name: "Book" })).toBeChecked();
  await expect(draft(first)).toHaveText('{"kind":"choice","optionId":38}');
});

test("fill preserves exact Unicode text and disabled choices cannot change the draft", async ({
  page,
}) => {
  await page.goto(fixturePage);
  const fill = question(page, "Fill question");
  const input = fill.getByRole("textbox", { name: "Câu trả lời" });
  const draftText = " ca\u0300 phê ";
  await input.focus();
  await page.keyboard.insertText(draftText);

  await expect(input).toHaveValue(draftText);
  await expect.poll(() => draft(fill).textContent()).toBe(
    JSON.stringify({ kind: "fill", text: draftText }),
  );

  const disabled = question(page, "Disabled choice question");
  const disabledApple = disabled.getByRole("radio", { name: "Apple" });
  await expect(disabledApple).toBeDisabled();
  // Send the pointer click while bypassing Playwright's own disabled check.
  await disabled.getByText("Apple", { exact: true }).click({ force: true });
  await expect(disabledApple).not.toBeChecked();
  await expect(draft(disabled)).toHaveText("null");
});

test("order controls keep repeated token IDs and logical keyboard focus at 360 px", async ({
  page,
}) => {
  await page.setViewportSize({ width: 360, height: 740 });
  await page.goto(fixturePage);
  const order = question(page, "Order question");
  const button = (name: string) => order.getByRole("button", { name, exact: true });
  const firstE = button("Thêm E (mục 1)");
  const secondE = button("Thêm E (mục 3)");
  const firstS = button("Thêm S (mục 2)");
  const secondS = button("Thêm S (mục 4)");
  await expect(draft(order)).toHaveText("null");
  await expect(order.getByRole("status")).toHaveText("Chưa có đáp án.");

  await firstE.focus();
  await page.keyboard.press("Enter");
  await expect(firstS).toBeFocused();
  await expect(draft(order)).toHaveText('{"kind":"order","tokenIds":[47]}');
  await page.keyboard.press("Tab");
  await expect(secondE).toBeFocused();
  await page.keyboard.press("Space");
  await expect(secondS).toBeFocused();
  await expect(draft(order)).toHaveText('{"kind":"order","tokenIds":[47,92]}');
  await page.keyboard.press("Shift+Tab");
  await expect(firstS).toBeFocused();
  await page.keyboard.press("Enter");
  await expect(draft(order)).toHaveText('{"kind":"order","tokenIds":[47,92,18]}');

  await expect(button("Đưa E ở vị trí 1 lên")).toBeDisabled();
  await expect(button("Đưa S ở vị trí 3 xuống")).toBeDisabled();
  await button("Đưa S ở vị trí 3 lên").focus();
  await page.keyboard.press("Enter");
  await expect(draft(order)).toHaveText('{"kind":"order","tokenIds":[47,18,92]}');
  await expect(order.getByText("E S E", { exact: true })).toBeVisible();
  await expect(order.getByRole("status")).toHaveText(
    "Thứ tự hiện tại gồm mục 1, mục 2, mục 3.",
  );
  await expect(button("Đưa S ở vị trí 2 lên")).toBeFocused();

  await button("Đưa S ở vị trí 2 xuống").focus();
  await page.keyboard.press("Space");
  await expect(draft(order)).toHaveText('{"kind":"order","tokenIds":[47,92,18]}');
  await expect(button("Đưa S ở vị trí 3 lên")).toBeFocused();

  await button("Trả E ở vị trí 2 về danh sách").focus();
  await page.keyboard.press("Enter");
  await expect(draft(order)).toHaveText('{"kind":"order","tokenIds":[47,18]}');
  await expect(secondE).toBeFocused();
  await expect(secondE).toBeInViewport();
  const pageOverflows = await page.evaluate(
    () => document.documentElement.scrollWidth > window.innerWidth,
  );
  expect(pageOverflows).toBe(false);
});

test("listening plays native media, recovers from failure, and releases a replaced source", async ({
  page,
}) => {
  const listeningAudio = createQuestionAudio(360);
  const speakerAudio = createQuestionAudio(520);
  const alternateAudio = createQuestionAudio(680);
  let listeningRequests = 0;
  let speakerRequests = 0;
  let alternateRequests = 0;
  let receiveFirstRoute!: (route: Route) => void;
  const firstListeningRoute = new Promise<Route>((resolve) => {
    receiveFirstRoute = resolve;
  });
  await page.route(`**${audioPaths.listening}`, (route) => {
    if (++listeningRequests === 1) {
      receiveFirstRoute(route);
      return;
    }
    return route.fulfill({ contentType: "audio/wav", body: listeningAudio });
  });
  await page.route(`**${audioPaths.speaker}`, (route) => {
    speakerRequests++;
    return route.fulfill({ contentType: "audio/wav", body: speakerAudio });
  });
  await page.route(`**${audioPaths.alternate}`, (route) => {
    alternateRequests++;
    return route.fulfill({ contentType: "audio/wav", body: alternateAudio });
  });
  await observeNativePlayback(page);
  await page.goto(fixturePage);
  const listening = question(page, "Listening question");
  const status = listening.getByRole("status");
  const listenButton = listening.getByRole("button", { name: "Nghe câu hỏi" });
  const speakerButton = listening.getByRole("button", { name: "Kiểm tra loa" });
  const answer = listening.getByRole("radio", { name: "Steady" });
  const selection = '{"kind":"listen","optionId":63}';

  await expect(status).toBeEmpty();
  expect([listeningRequests, speakerRequests, alternateRequests]).toEqual([0, 0, 0]);
  await listening.getByText("Steady", { exact: true }).click();
  await expect(draft(listening)).toHaveText(selection);

  await speakerButton.focus();
  await page.keyboard.press("Enter");
  await expect(status).toHaveText("Đang phát âm thanh kiểm tra loa.");
  await expect.poll(() => playbackState(page, audioPaths.speaker)).toEqual({
    paused: false,
    hasSource: true,
  });
  expect(speakerRequests).toBeGreaterThan(0);
  expect(listeningRequests).toBe(0);

  await listenButton.focus();
  await page.keyboard.press("Enter");
  const heldRoute = await firstListeningRoute;
  await expect(status).toHaveText("Đang tải âm thanh câu hỏi…");
  await heldRoute.abort("failed");
  await expect(
    listening.getByText("Không thể phát âm thanh câu hỏi."),
  ).toBeVisible();
  await expect(draft(listening)).toHaveText(selection);

  const retry = listening.getByRole("button", { name: "Thử lại" });
  await retry.focus();
  await page.keyboard.press("Enter");
  await expect(status).toHaveText("Đang phát âm thanh câu hỏi.");
  await expect.poll(() => playbackState(page, audioPaths.listening)).toEqual({
    paused: false,
    hasSource: true,
  });
  expect(listeningRequests).toBeGreaterThanOrEqual(2);
  await expect(retry).toHaveCount(0);
  await expect(listenButton).toBeFocused();
  await expect(draft(listening)).toHaveText(selection);

  expect(await playbackState(page, audioPaths.listening)).toEqual({
    paused: false,
    hasSource: true,
  });
  await listening.getByRole("button", { name: "Switch listening source" }).click();
  await expect(status).toBeEmpty();
  await expect.poll(() => playbackState(page, audioPaths.listening)).toEqual({
    paused: true,
    hasSource: false,
  });
  expect(alternateRequests).toBe(0);
  await listenButton.focus();
  await page.keyboard.press("Space");
  await expect.poll(() => playbackState(page, audioPaths.alternate)).toEqual({
    paused: false,
    hasSource: true,
  });
  await expect(draft(listening)).toHaveText(selection);
  await expect(answer).toBeChecked();

  const learnerDom = await listening.getByRole("article").innerHTML();
  expect(learnerDom).not.toMatch(/transcript|correctOptionId|answerKey|question-.*\.wav/i);
});
