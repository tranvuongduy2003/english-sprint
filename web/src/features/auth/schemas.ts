import { z } from 'zod'

export const loginFormSchema = z.object({
  username: z
    .string()
    .trim()
    .min(1, 'Username is required.')
    .max(64, 'Username cannot exceed 64 characters.')
    .regex(
      /^[a-zA-Z0-9][a-zA-Z0-9._-]*$/,
      'Username must start with a letter or digit and use only ASCII letters, digits, dots, underscores or hyphens.',
    ),
  password: z.string().min(1, 'Password is required.'),
})

export type LoginFormValues = z.infer<typeof loginFormSchema>

export type LoginLocationState = {
  from?: string
  reason?: 'session-expired'
}
