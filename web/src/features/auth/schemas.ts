import { z } from 'zod'

export const loginFormSchema = z.object({
  email: z
    .string()
    .trim()
    .min(1, 'Email is required.')
    .max(254, 'Email cannot exceed 254 characters.')
    .email('Email address format is invalid.'),
  password: z.string().min(1, 'Password is required.'),
})

export type LoginFormValues = z.infer<typeof loginFormSchema>

export type LoginLocationState = {
  from?: string
  reason?: 'session-expired'
}
