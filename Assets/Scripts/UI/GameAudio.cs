using System;
using UnityEngine;

namespace Pecunia.UI
{
    public enum Sfx
    {
        Bell, Gavel, Scales, Loupe, Pointer, NoStock, Chest, Book, Item,
        DealDone, DealCancel, DealFail, Customer, Chat
    }

    public enum Music { Morning, Day, Evening, Tavern }

    // Усі звуки налаштовуються в Inspector. Порожнє поле означає тишу.
    public sealed class GameAudio : MonoBehaviour
    {
        [Serializable]
        public sealed class Cue
        {
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
        }

        [Header("Загальна гучність")]
        [Range(0f, 1f)] public float musicVolume = 0.5f;
        [Range(0f, 1f)] public float sfxVolume = 1f;
        [Tooltip("За скільки секунд одна музика змінює іншу.")]
        public float fadeSeconds = 2f;

        [Header("Музика")]
        public Cue morning = new Cue();
        public Cue day = new Cue();
        public Cue evening = new Cue();
        public Cue tavern = new Cue();

        [Header("Предмети на прилавку")]
        public Cue bell = new Cue();
        public Cue gavel = new Cue();
        public Cue scales = new Cue();
        public Cue loupe = new Cue();
        public Cue pointer = new Cue();
        public Cue noStock = new Cue();
        public Cue chest = new Cue();
        public Cue book = new Cue();
        public Cue item = new Cue();

        [Header("Події")]
        public Cue dealDone = new Cue();
        public Cue dealCancel = new Cue();
        public Cue dealFail = new Cue();
        public Cue customer = new Cue();
        public Cue chat = new Cue();

        [Header("Джерела (створює меню)")]
        public AudioSource sfxSource;
        public AudioSource musicA;
        public AudioSource musicB;

        AudioSource current;
        Cue playing;

        public void Play(Sfx sound)
        {
            Cue cue = Find(sound);
            if (cue != null && cue.clip != null && sfxSource != null)
                sfxSource.PlayOneShot(cue.clip, cue.volume * sfxVolume);
        }

        public void SetMusic(Music music)
        {
            Cue cue = music == Music.Morning ? morning : music == Music.Day ? day
                : music == Music.Evening ? evening : tavern;
            if (cue == playing || musicA == null || musicB == null)
                return;

            playing = cue;
            // Та сама доріжка на дві пори дня не починається заново.
            if (current != null && current.clip == cue.clip)
                return;

            current = current == musicA ? musicB : musicA;
            current.clip = cue.clip;
            current.loop = true;
            current.volume = 0f;
            if (cue.clip != null)
                current.Play();
        }

        void Update()
        {
            Fade(musicA);
            Fade(musicB);
        }

        void Fade(AudioSource source)
        {
            if (source == null)
                return;

            float target = source == current && playing != null ? playing.volume * musicVolume : 0f;
            float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds);
            source.volume = Mathf.MoveTowards(source.volume, target, step);
            if (source != current && source.volume <= 0f && source.isPlaying)
                source.Stop();
        }

        Cue Find(Sfx sound)
        {
            switch (sound)
            {
                case Sfx.Bell: return bell;
                case Sfx.Gavel: return gavel;
                case Sfx.Scales: return scales;
                case Sfx.Loupe: return loupe;
                case Sfx.Pointer: return pointer;
                case Sfx.NoStock: return noStock;
                case Sfx.Chest: return chest;
                case Sfx.Book: return book;
                case Sfx.Item: return item;
                case Sfx.DealDone: return dealDone;
                case Sfx.DealCancel: return dealCancel;
                case Sfx.DealFail: return dealFail;
                case Sfx.Customer: return customer;
                default: return chat;
            }
        }
    }
}
