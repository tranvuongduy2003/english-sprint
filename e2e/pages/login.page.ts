import type { Locator, Page } from "@playwright/test";

export class LoginPage {
  readonly page: Page;
  readonly usernameInput: Locator;
  readonly passwordInput: Locator;
  readonly submitButton: Locator;
  readonly errorAlert: Locator;

  constructor(page: Page) {
    this.page = page;
    this.usernameInput = page.getByLabel("Tên đăng nhập");
    this.passwordInput = page.locator("#login-password");
    this.submitButton = page.getByRole("button", { name: "Log in" });
    this.errorAlert = page.getByRole("alert");
  }

  async goto(): Promise<void> {
    await this.page.goto("/login");
  }

  async login(username: string, password: string): Promise<void> {
    await this.usernameInput.fill(username);
    await this.passwordInput.fill(password);
    await this.submitButton.click();
  }

  async expectUsernameError(message: string): Promise<void> {
    await this.usernameInput
      .locator("..")
      .getByText(message)
      .waitFor();
  }

  async expectPasswordError(message: string): Promise<void> {
    await this.page
      .locator("#login-password")
      .locator("..")
      .getByText(message)
      .waitFor();
  }

  async expectRootError(message: string): Promise<void> {
    await this.errorAlert.getByText(message).waitFor();
  }
}
