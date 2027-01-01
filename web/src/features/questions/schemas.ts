type LearnerQuestionIdentity = {
  questionId: number
  versionId: number
  prompt: string
}

type QuestionOption = {
  id: number
  label: string
}

export type QuestionToken = {
  id: number
  value: string
}

export type LearnerQuestion = LearnerQuestionIdentity &
  (
    | { kind: 'choice'; options: readonly QuestionOption[] }
    | { kind: 'fill' }
    | { kind: 'order'; tokens: readonly QuestionToken[]; joiner: 'space' | 'empty' }
    | { kind: 'listen'; options: readonly QuestionOption[]; mediaReference: number }
  )

export type QuestionDraft =
  | { kind: 'choice' | 'listen'; optionId: number }
  | { kind: 'fill'; text: string }
  | { kind: 'order'; tokenIds: readonly number[] }

export type QuestionAudioSources = {
  listeningSrc: string
  speakerCheckSrc: string
}

export type QuestionRendererProps = {
  question: LearnerQuestion
  draft: QuestionDraft | null
  onDraftChange: (draft: QuestionDraft) => void
  disabled?: boolean
  audio?: QuestionAudioSources
}
