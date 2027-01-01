import { useId } from 'react'

import { Field, FieldLabel } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group'

import type { QuestionRendererProps } from '../schemas'
import { OrderAnswer } from './order-answer'
import { QuestionAudio } from './question-audio'

export function QuestionRenderer({
  question,
  draft,
  onDraftChange,
  disabled = false,
  audio,
}: QuestionRendererProps) {
  const id = useId()
  const promptId = `${id}-prompt`
  const inputId = `${id}-fill`

  return (
    <article aria-labelledby={promptId} className="flex min-w-0 flex-col gap-4">
      <h2 id={promptId} lang="en" className="text-base font-semibold wrap-anywhere">
        {question.prompt}
      </h2>

      {question.kind === 'listen' && (
        <QuestionAudio
          key={JSON.stringify([
            question.questionId,
            question.versionId,
            question.mediaReference,
            audio?.listeningSrc,
            audio?.speakerCheckSrc,
          ])}
          sources={audio}
          disabled={disabled}
        />
      )}

      {(question.kind === 'choice' || question.kind === 'listen') && (
        <RadioGroup
          aria-labelledby={promptId}
          name={`${id}-choice`}
          value={question.kind === draft?.kind ? draft.optionId : null}
          disabled={disabled}
          onValueChange={(optionId: unknown) => {
            if (!disabled && typeof optionId === 'number') {
              onDraftChange({ kind: question.kind, optionId })
            }
          }}
        >
          {question.options.map((option) => {
            const optionId = `${id}-option-${option.id}`
            const labelId = `${optionId}-label`
            return (
              <Field key={option.id} orientation="horizontal">
                <RadioGroupItem
                  id={optionId}
                  value={option.id}
                  aria-labelledby={labelId}
                  onKeyDown={(event) => {
                    if (event.key === ' ' && !disabled) {
                      // Dispatch a separate click because Base UI cancels the composite Space event.
                      event.preventDefault()
                      if (!event.repeat) {
                        event.currentTarget.click()
                      }
                    }
                  }}
                />
                <FieldLabel id={labelId} htmlFor={optionId} className="min-w-0">
                  <span lang="en" className="wrap-anywhere">
                    {option.label}
                  </span>
                </FieldLabel>
              </Field>
            )
          })}
        </RadioGroup>
      )}

      {question.kind === 'fill' && (
        <Field>
          <FieldLabel htmlFor={inputId}>Câu trả lời</FieldLabel>
          <Input
            id={inputId}
            aria-describedby={promptId}
            type="text"
            value={draft?.kind === 'fill' ? draft.text : ''}
            disabled={disabled}
            onChange={(event) => {
              if (!disabled) {
                onDraftChange({ kind: 'fill', text: event.currentTarget.value })
              }
            }}
          />
        </Field>
      )}

      {question.kind === 'order' && (
        <OrderAnswer
          key={`${question.questionId}-${question.versionId}`}
          tokens={question.tokens}
          joiner={question.joiner}
          draftIds={draft?.kind === 'order' ? draft.tokenIds : []}
          onChange={(tokenIds) => onDraftChange({ kind: 'order', tokenIds })}
          disabled={disabled}
        />
      )}
    </article>
  )
}
