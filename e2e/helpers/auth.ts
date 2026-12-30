import type { Page } from "@playwright/test";
import type { SeedUser } from "../fixtures/seed-data";
import { SEED_PASSWORD } from "../fixtures/seed-data";

export async function loginAs(page: Page, user: SeedUser): Promise<void> {
  await page.goto("/login");
  await page.locator("#login-email").fill(user.email);
  await page.locator("#login-password").fill(SEED_PASSWORD);
  await page.getByRole("button", { name: "Log in" }).click();
  await page.waitForURL("/");
}
