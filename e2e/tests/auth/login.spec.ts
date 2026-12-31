import { test, expect } from "../../fixtures/auth.fixture";
import { LoginPage } from "../../pages/login.page";
import { demoUser, SEED_PASSWORD } from "../../fixtures/seed-data";

test.describe("User login", () => {
  let loginPage: LoginPage;

  test.beforeEach(async ({ page }) => {
    loginPage = new LoginPage(page);
    await loginPage.goto();
  });

  test("seed user logs in and sees dashboard", async ({ page }) => {
    await expect(loginPage.usernameInput).toHaveAttribute(
      "autocomplete",
      "username",
    );
    await loginPage.login(demoUser.username, SEED_PASSWORD);

    await page.waitForURL("/");
    await expect(
      page.getByRole("heading", { level: 1 }),
    ).toContainText(`Welcome back, ${demoUser.displayName}`);
  });

  test("invalid credentials show error message", async () => {
    await loginPage.login(demoUser.username, "WrongPassword123!");

    await loginPage.expectRootError("Username or password is incorrect.");
  });

  test("unknown username shows the same credentials error", async () => {
    await loginPage.login("nobody-e2e", "Whatever123!");

    await loginPage.expectRootError("Username or password is incorrect.");
  });

  test("an email address is rejected as a username", async ({ page }) => {
    await loginPage.login(demoUser.email, SEED_PASSWORD);

    await loginPage.expectUsernameError(
      "Username must start with a letter or digit and use only ASCII letters, digits, dots, underscores or hyphens.",
    );
    await expect(page).toHaveURL("/login");
  });

  test("empty form shows client validation", async ({ page }) => {
    await loginPage.submitButton.click();

    await loginPage.expectUsernameError("Username is required.");
    await loginPage.expectPasswordError("Password is required.");
    await expect(page).toHaveURL("/login");
  });

  test("redirects to originally requested page after login", async ({
    page,
  }) => {
    await page.goto("/");
    await page.waitForURL(/\/login/);

    await loginPage.login(demoUser.username, SEED_PASSWORD);

    await page.waitForURL("/");
  });
});
