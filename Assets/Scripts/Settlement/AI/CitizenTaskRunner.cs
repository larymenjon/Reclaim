using System;
using System.Collections;
using System.Collections.Generic;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Executa a rotina do comportamento atual como uma corrotina própria, sem StartCoroutine.
    /// Motivo: a IA precisa interromper a rotina a qualquer momento (sono, frio, abrigo) e liberar
    /// o que ela reservou. Parar aqui descarta toda a pilha e roda os blocos finally de cada etapa,
    /// o que StopCoroutine não garante com rotinas aninhadas.
    /// Valores aceitos no yield: null (próximo quadro), float (espera em segundos de jogo)
    /// e IEnumerator (etapa aninhada).
    /// </summary>
    public class CitizenTaskRunner
    {
        private const int MaxStepsPerFrame = 32;

        private readonly Stack<IEnumerator> _stack = new Stack<IEnumerator>();
        private float _resumeAt;

        public bool IsRunning => _stack.Count > 0;

        public void Start(IEnumerator routine, float now)
        {
            Stop();
            if (routine == null)
            {
                return;
            }

            _stack.Push(routine);
            _resumeAt = now;
        }

        public void Stop()
        {
            while (_stack.Count > 0)
            {
                IEnumerator routine = _stack.Pop();
                if (routine is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }

        public void Tick(float now)
        {
            if (_stack.Count == 0 || now < _resumeAt)
            {
                return;
            }

            for (int step = 0; step < MaxStepsPerFrame && _stack.Count > 0; step++)
            {
                IEnumerator top = _stack.Peek();
                if (!top.MoveNext())
                {
                    _stack.Pop();
                    if (top is IDisposable disposable)
                    {
                        disposable.Dispose();
                    }

                    continue;
                }

                object yielded = top.Current;
                if (yielded is IEnumerator nested)
                {
                    _stack.Push(nested);
                    continue;
                }

                if (yielded is float seconds)
                {
                    _resumeAt = now + seconds;
                }

                return;
            }
        }
    }
}
