import { useLayoutEffect, useRef, useState } from 'react'

import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Spinner } from '@/components/ui/spinner'

import type { QuestionAudioSources } from '../schemas'

type AudioTrack = 'listening' | 'speakerCheck'
type Playback = { track: AudioTrack; phase: 'loading' | 'playing' | 'error' }

const trackDescriptions = {
  listening: 'âm thanh câu hỏi',
  speakerCheck: 'âm thanh kiểm tra loa',
}

export function QuestionAudio({
  sources,
  disabled,
}: {
  sources?: QuestionAudioSources
  disabled: boolean
}) {
  const [playback, setPlayback] = useState<Playback | null>(null)
  const releaseCurrent = useRef<(() => void) | null>(null)
  const listeningButton = useRef<HTMLButtonElement>(null)
  const speakerCheckButton = useRef<HTMLButtonElement>(null)

  useLayoutEffect(() => () => releaseCurrent.current?.(), [])

  function play(track: AudioTrack) {
    if (disabled || !sources) {
      return
    }

    releaseCurrent.current?.()
    const player = new Audio()

    function release() {
      releaseCurrent.current = null
      player.removeEventListener('playing', handlePlaying)
      player.removeEventListener('ended', handleEnded)
      player.removeEventListener('error', handleFailure)
      player.pause()
      player.removeAttribute('src')
      player.load()
    }

    function handlePlaying() {
      if (releaseCurrent.current === release) {
        setPlayback({ track, phase: 'playing' })
      }
    }

    function handleEnded() {
      if (releaseCurrent.current === release) {
        release()
        setPlayback(null)
      }
    }

    function handleFailure() {
      if (releaseCurrent.current === release) {
        release()
        setPlayback({ track, phase: 'error' })
      }
    }

    player.addEventListener('playing', handlePlaying)
    player.addEventListener('ended', handleEnded)
    player.addEventListener('error', handleFailure)
    releaseCurrent.current = release
    setPlayback({ track, phase: 'loading' })

    player.src = track === 'listening' ? sources.listeningSrc : sources.speakerCheckSrc
    void player.play().catch(handleFailure)
  }

  if (!sources) {
    return (
      <Alert variant="destructive">
        <AlertDescription>Âm thanh chưa có sẵn.</AlertDescription>
      </Alert>
    )
  }

  const trackDescription = playback ? trackDescriptions[playback.track] : ''
  const isLoading = playback?.phase === 'loading'

  return (
    <div className="flex flex-col gap-2">
      <div className="flex flex-wrap gap-2">
        <Button
          type="button"
          variant="outline"
          ref={listeningButton}
          disabled={disabled || (isLoading && playback.track === 'listening')}
          focusableWhenDisabled={!disabled}
          onClick={() => play('listening')}
        >
          Nghe câu hỏi
        </Button>
        <Button
          type="button"
          variant="outline"
          ref={speakerCheckButton}
          disabled={disabled || (isLoading && playback.track === 'speakerCheck')}
          focusableWhenDisabled={!disabled}
          onClick={() => play('speakerCheck')}
        >
          Kiểm tra loa
        </Button>
      </div>

      <p role="status" className="text-muted-foreground flex items-center gap-2 text-sm">
        {isLoading && (
          <>
            <Spinner aria-hidden="true" />
            Đang tải {trackDescription}…
          </>
        )}
        {playback?.phase === 'playing' && <>Đang phát {trackDescription}.</>}
      </p>

      {playback?.phase === 'error' && (
        <div className="flex flex-col items-start gap-2">
          <Alert variant="destructive">
            <AlertDescription>Không thể phát {trackDescription}.</AlertDescription>
          </Alert>
          <Button
            type="button"
            variant="outline"
            disabled={disabled}
            onClick={() => {
              const target = playback.track === 'listening' ? listeningButton : speakerCheckButton
              target.current?.focus()
              play(playback.track)
            }}
          >
            Thử lại
          </Button>
        </div>
      )}
    </div>
  )
}
