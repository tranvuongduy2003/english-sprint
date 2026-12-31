import type { Page } from "@playwright/test";
import type { SeedUser } from "../fixtures/seed-data";
import { SEED_PASSWORD } from "../fixtures/seed-data";
import { LoginPage } from "../pages/login.page";

export async function loginAs(page: Page, user: SeedUser): Promise<void> {
  const loginPage = new LoginPage(page);
  await loginPage.goto();
  await loginPage.login(user.username, SEED_PASSWORD);
  await page.waitForURL("/");
}
