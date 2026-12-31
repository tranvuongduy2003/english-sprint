import { useId, useLayoutEffect, useRef } from 'react'

import { Button } from '@/components/ui/button'

import type { QuestionToken } from '../schemas'

type OrderAnswerProps = {
  tokens: readonly QuestionToken[]
  joiner: 'space' | 'empty'
  draftIds: readonly number[]
  onChange: (tokenIds: readonly number[]) => void
  disabled: boolean
}

type PendingFocus = {
  origin: HTMLButtonElement
  previousIds: readonly number[]
  nextIds: readonly number[]
  targetId: string
}

function sameIds(first: readonly number[], second: readonly number[]) {
  return first.length === second.length && first.every((id, index) => id === second[index])
}

export function OrderAnswer({ tokens, joiner, draftIds, onChange, disabled }: OrderAnswerProps) {
  const id = useId()
  const pendingFocus = useRef<PendingFocus | null>(null)
  const bankHeading = `${id}-bank`
  const draftHeading = `${id}-draft`

  const indexedTokens = tokens.map((token, index) => ({ ...token, position: index + 1 }))
  const tokensById = new Map(indexedTokens.map((token) => [token.id, token]))
  const selectedIds = new Set(draftIds)
  const selected = Array.from(selectedIds, (tokenId) => tokensById.get(tokenId)).filter(
    (token) => token !== undefined,
  )
  const available = indexedTokens.filter((token) => !selectedIds.has(token.id))

  useLayoutEffect(() => {
    const pending = pendingFocus.current
    if (!pending || sameIds(draftIds, pending.previousIds)) {
      return
    }

    pendingFocus.current = null
    const { origin, nextIds, targetId } = pending
    const { activeElement, body } = origin.ownerDocument
    if (
      disabled ||
      !sameIds(draftIds, nextIds) ||
      (activeElement !== origin && activeElement !== body)
    ) {
      return
    }

    origin.ownerDocument.getElementById(targetId)?.focus()
  }, [disabled, draftIds])

  function buttonId(action: 'add' | 'remove' | 'up' | 'down', tokenId: number) {
    return `${id}-${action}-${tokenId}`
  }

  function commit(nextIds: number[], origin: HTMLButtonElement, targetId: string) {
    if (disabled) {
      return
    }

    pendingFocus.current =
      origin.ownerDocument.activeElement === origin
        ? { origin, previousIds: draftIds, nextIds, targetId }
        : null
    onChange(nextIds)
  }

  function move(index: number, offset: -1 | 1, origin: HTMLButtonElement) {
    const destination = index + offset
    if (destination < 0 || destination >= selected.length) {
      return
    }

    const nextIds = selected.map((token) => token.id)
    const [moved] = nextIds.splice(index, 1)
    nextIds.splice(destination, 0, moved)
    const targetAction =
      destination === 0
        ? 'down'
        : destination === nextIds.length - 1
          ? 'up'
          : offset < 0
            ? 'up'
            : 'down'
    commit(nextIds, origin, buttonId(targetAction, moved))
  }

  return (
    <div className="flex min-w-0 flex-col gap-4">
      <div className="flex min-w-0 flex-col gap-2">
        <h3 id={bankHeading} className="text-sm font-medium">
          Mục có thể chọn
        </h3>
        {available.length > 0 ? (
          <ul aria-labelledby={bankHeading} className="flex min-w-0 flex-wrap gap-2">
            {available.map((token, index) => {
              const nextInBank = available[index + 1] ?? available[index - 1]
              return (
                <li key={token.id} className="max-w-full min-w-0">
                  <Button
                    id={buttonId('add', token.id)}
                    type="button"
                    variant="outline"
                    className="h-auto min-h-8 max-w-full py-1"
                    aria-label={`Thêm ${token.value} (mục ${token.position})`}
                    disabled={disabled}
                    onClick={(event) =>
                      commit(
                        [...selected.map((item) => item.id), token.id],
                        event.currentTarget,
                        nextInBank ? buttonId('add', nextInBank.id) : buttonId('remove', token.id),
                      )
                    }
                  >
                    <span lang="en" className="min-w-0 text-start wrap-anywhere whitespace-normal">
                      {token.value}
                    </span>
                  </Button>
                </li>
              )
            })}
          </ul>
        ) : (
          <p className="text-muted-foreground text-sm">Đã chọn tất cả các mục.</p>
        )}
      </div>

      <div className="flex min-w-0 flex-col gap-2">
        <h3 id={draftHeading} className="text-sm font-medium">
          Thứ tự hiện tại
        </h3>
        <p className="wrap-anywhere whitespace-pre-wrap">
          {selected.length > 0 ? (
            <span lang="en">
              {selected.map((token) => token.value).join(joiner === 'space' ? ' ' : '')}
            </span>
          ) : (
            'Chưa có đáp án.'
          )}
        </p>
        <p role="status" aria-atomic="true" className="sr-only">
          {selected.length > 0
            ? `Thứ tự hiện tại gồm ${selected.map((token) => `mục ${token.position}`).join(', ')}.`
            : 'Chưa có đáp án.'}
        </p>
        {selected.length > 0 && (
          <ol aria-labelledby={draftHeading} className="flex flex-col gap-2">
            {selected.map((token, index) => (
              <li key={token.id} className="flex min-w-0 flex-wrap items-center gap-2">
                <span lang="en" className="min-w-0 wrap-anywhere">
                  {token.value}
                </span>
                <div className="flex flex-wrap gap-2">
                  <Button
                    id={buttonId('up', token.id)}
                    type="button"
                    size="sm"
                    variant="outline"
                    disabled={disabled || index === 0}
                    aria-label={`Đưa ${token.value} ở vị trí ${index + 1} lên`}
                    onClick={(event) => move(index, -1, event.currentTarget)}
                  >
                    Lên
                  </Button>
                  <Button
                    id={buttonId('down', token.id)}
                    type="button"
                    size="sm"
                    variant="outline"
                    disabled={disabled || index === selected.length - 1}
                    aria-label={`Đưa ${token.value} ở vị trí ${index + 1} xuống`}
                    onClick={(event) => move(index, 1, event.currentTarget)}
                  >
                    Xuống
                  </Button>
                  <Button
                    id={buttonId('remove', token.id)}
                    type="button"
                    size="sm"
                    variant="ghost"
                    disabled={disabled}
                    aria-label={`Trả ${token.value} ở vị trí ${index + 1} về danh sách`}
                    onClick={(event) =>
                      commit(
                        selected.filter((item) => item.id !== token.id).map((item) => item.id),
                        event.currentTarget,
                        buttonId('add', token.id),
                      )
                    }
                  >
                    Trả lại
                  </Button>
                </div>
              </li>
            ))}
          </ol>
        )}
      </div>
    </div>
  )
}
