import { expect, test } from "@playwright/test";

test("the former registration address leads to sign-in", async ({ page }) => {
  await page.goto("/register");
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.getByRole("heading", { name: "Log in" })).toBeVisible();
  await expect(page.getByRole("link", { name: "Register" })).toHaveCount(0);
});
