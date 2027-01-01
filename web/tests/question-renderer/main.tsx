import { StrictMode, useId, useState, type ReactNode } from 'react'
import { createRoot } from 'react-dom/client'

import { Button } from '@/components/ui/button'
import {
  QuestionRenderer,
  type LearnerQuestion,
  type QuestionDraft,
  type QuestionRendererProps,
} from '@/features/questions'
import '@/index.css'

const choice: LearnerQuestion = {
  kind: 'choice',
  questionId: 101,
  versionId: 201,
  prompt: 'Which word matches <strong>fruit</strong>?',
  options: [
    { id: 42, label: 'Bridge' },
    { id: 17, label: 'Apple' },
    { id: 38, label: 'Book' },
    { id: 23, label: 'Window' },
  ],
}

const fill: LearnerQuestion = {
  kind: 'fill',
  questionId: 102,
  versionId: 202,
  prompt: 'Type a color in English.',
}

const order: LearnerQuestion = {
  kind: 'order',
  questionId: 103,
  versionId: 203,
  prompt: 'Arrange the letters to make a word meaning “notices”.',
  tokens: [
    { id: 47, value: 'E' },
    { id: 18, value: 'S' },
    { id: 92, value: 'E' },
    { id: 31, value: 'S' },
  ],
  joiner: 'space',
}

const listening: LearnerQuestion = {
  kind: 'listen',
  questionId: 104,
  versionId: 204,
  prompt: 'Which sound did you hear?',
  mediaReference: 301,
  options: [
    { id: 63, label: 'Steady' },
    { id: 21, label: 'Rising' },
    { id: 19, label: 'Falling' },
    { id: 52, label: 'Interrupted' },
  ],
}

const listeningSrc = '/tests/question-renderer/question-listening.wav'
const alternateListeningSrc = '/tests/question-renderer/question-listening-alt.wav'
const speakerCheckSrc = '/tests/question-renderer/question-speaker-check.wav'

type FixtureProps = Omit<QuestionRendererProps, 'draft' | 'onDraftChange'> & {
  name: string
  children?: ReactNode
}

export function Fixture({ name, children, ...rendererProps }: FixtureProps) {
  const headingId = useId()
  const [draft, setDraft] = useState<QuestionDraft | null>(null)

  return (
    <section aria-labelledby={headingId} className="flex min-w-0 flex-col gap-3">
      <p id={headingId} lang="en" className="text-muted-foreground text-sm font-medium">
        {name}
      </p>
      <QuestionRenderer {...rendererProps} draft={draft} onDraftChange={setDraft} />
      <p data-testid="draft" className="text-muted-foreground font-mono text-sm wrap-anywhere">
        {JSON.stringify(draft)}
      </p>
      {children}
    </section>
  )
}

export function TestHarness() {
  const [isAlternateSource, setIsAlternateSource] = useState(false)

  return (
    <main className="mx-auto flex max-w-lg flex-col gap-8 px-4 py-6">
      <h1 lang="en" className="text-lg font-semibold">
        Synthetic question renderer fixture
      </h1>
      <Fixture name="Choice question" question={choice} />
      <Fixture name="Duplicate choice question" question={choice} />
      <Fixture name="Fill question" question={fill} />
      <Fixture name="Order question" question={order} />
      <Fixture
        name="Listening question"
        question={listening}
        audio={{
          listeningSrc: isAlternateSource ? alternateListeningSrc : listeningSrc,
          speakerCheckSrc,
        }}
      >
        <Button
          type="button"
          variant="outline"
          className="self-start"
          lang="en"
          onClick={() => setIsAlternateSource((current) => !current)}
        >
          Switch listening source
        </Button>
      </Fixture>
      <Fixture name="Disabled choice question" question={choice} disabled />
    </main>
  )
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <TestHarness />
  </StrictMode>,
)
