using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

// The User Control item template is documented at http://go.microsoft.com/fwlink/?LinkId=234236

namespace SoundLibrary
{
    public partial class SoundItemControl : UserControl, INotifyPropertyChanged
    {
        public string EndMarkerText = "This is the end";
        const string DurationFormattingString = @"hh\:mm\:ss\.ff";

        private bool resetOnNextPlay = true;

        const double MinimumSoundDurationInSeconds = 0.15;

        public DispatcherTimer SoundPlayerTimer { get; set; }

        public SoundFile SourceSound
        {
            get { return (SoundFile)GetValue(SourceSoundProperty); }
            set
            {
                SetValue(SourceSoundProperty, value);
                if(value != null)
                { 
                    SourceSound.ReadyToLoad += SourceSound_ReadyToLoad;
                    SourceSound.Stop += SourceSound_Stop;
                    SourceSound.Pause += SourceSound_Pause;
                    SourceSound.PlayFromCurrentPosition += SourceSound_PlayFromCurrentPosition;
                    SourceSound.PlayFromStart += SourceSound_PlayFromStart;

                    // If the file is already ready to load go ahead and do it!
                    if (SourceSound.ReadyToLoadFile)
                    {
                        this.LoadSoundFileData();
                    }
                }
                NotifyPropertyChanged();
            }
        }

        private double tempStartSeconds;
        public double TempStartSeconds
        {
            get
            {
                return (this.tempStartSeconds);
            }

            set
            {
                if (value != this.tempStartSeconds)
                {
                    this.tempStartSeconds = value;
                    NotifyPropertyChanged();
                    NotifyPropertyChanged("TempStartSecondsString");
                }
            }
        }

        public String TempStartSecondsString
        {
            get
            {
                return (TimeSpan.FromSeconds(TempStartSeconds).ToString(DurationFormattingString));
            }
        }

        private double tempEndSeconds;
        public double TempEndSeconds
        {
            get
            {
                return (this.tempEndSeconds);
            }

            set
            {
                if (value != this.tempEndSeconds)
                {
                    this.tempEndSeconds = value;
                    NotifyPropertyChanged();
                    NotifyPropertyChanged("TempEndSecondsString");
                }
            }
        }

        public String TempEndSecondsString
        {
            get
            {
                return (TimeSpan.FromSeconds(TempEndSeconds).ToString(DurationFormattingString));
            }
        }

        private TimeSpan tempTimeSpan;

        public TimeSpan TempTimeSpan
        {
            get
            {
                return (this.tempTimeSpan);
            }

            set
            {
                if(value != this.tempTimeSpan)
                {
                    this.tempTimeSpan = value;
                    NotifyPropertyChanged();
                }
            }
        }

        public static readonly DependencyProperty SourceSoundProperty =
            DependencyProperty.Register("SourceSound", typeof(SoundFile), typeof(SoundItemControl), new PropertyMetadata(null));


        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register("Title", typeof(string), typeof(SoundItemControl), null);


        public event PropertyChangedEventHandler PropertyChanged;

        // This method is called by the Set accessor of each property. 
        // The CallerMemberName attribute that is applied to the optional propertyName 
        // parameter causes the property name of the caller to be substituted as an argument. 
        private void NotifyPropertyChanged([CallerMemberName] String propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public SoundItemControl()
        {
            this.InitializeComponent();

            SoundPlayerTimer = new DispatcherTimer();
            SoundPlayerTimer.Tick += SoundPlayerTimer_Tick;
            SoundPlayerTimer.Interval = TimeSpan.FromSeconds(0.01);
        }

        async Task LoadSoundFileData()
        {
            if (SourceSound.SourceFile != null)
            {
                var stream = await SourceSound.SourceFile.OpenAsync(Windows.Storage.FileAccessMode.Read);
                SoundPlayer.SetSource(stream, SourceSound.SourceFile.ContentType);
                InitializePositions();
                SourceSound.ReadyToPlayFile = true;
            }
            else
            {
                SourceSound.ReadyToPlayFile = false;
            }
        }

        async void SourceSound_ReadyToLoad(object sender, EventArgs e)
        {
            await this.LoadSoundFileData();
        }

        public static readonly DependencyProperty NotifySoundEndedProperty =
            DependencyProperty.Register("NotifySoundEnded", typeof(EventHandler), typeof(SoundItemControl), new PropertyMetadata(null));

        /*
                private event EventHandler SoundEndedHandler;

                public event EventHandler NotifySoundEnded
                {
                    add { SoundEndedHandler += value; }
                    remove { SoundEndedHandler -= value; }
                }
        */
        public event EventHandler NotifySoundEnded;

        protected virtual void OnNotifySoundEnded(EventArgs e)
        {
            //SoundEndedHandler?.Invoke(this, e);
            NotifySoundEnded?.Invoke(this, e);
        }

        void SourceSound_Pause(object sender, EventArgs e)
        {
            PauseSound();
        }

        void SourceSound_Stop(object sender, EventArgs e)
        {
            StopSound();
        }

        void SourceSound_PlayFromStart(object sender, EventArgs e)
        {
            PlaySoundFromStart();
        }

        void SourceSound_PlayFromCurrentPosition(object sender, EventArgs e)
        {
            PlaySoundFromCurrentPosition();
        }


        void SoundPlayer_MediaOpened(object sender, RoutedEventArgs e)
        {
            InitializePositions();
        }

        void SoundPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            SourceSound.StopSound();

            EventArgs soundEndedEvent = new EventArgs();
            OnNotifySoundEnded(soundEndedEvent);
        }

        void SoundPlayer_MarkerReached(object sender, TimelineMarkerRoutedEventArgs e)
        {
            if (string.Equals(EndMarkerText, e.Marker.Text))
            {
                StopSound();
            }
        }

        private void SoundPlayerTimer_Tick(object sender, object e)
        {
            if (SoundPlayer.CurrentState == MediaElementState.Playing)
            {
                this.SourceSound.CurrentPlayPosition = SoundPlayer.Position.TotalSeconds - this.SourceSound.StartSeconds;
            }
        }

        private void InitializePositions()
        {
            // Sanity check on the End Seconds slider
            if(this.SourceSound.EndSeconds <= SourceSound.StartSeconds)
            {
                this.SourceSound.EndSeconds = this.SoundPlayer.NaturalDuration.TimeSpan.TotalSeconds;
            }

            this.SourceSound.CurrentPlayPosition = 0.0;

            SoundPlayer.Position = SourceSound.StartSecondsTimeSpan;
        }

        public void StopSound()
        {
            SoundPlayerTimer.Stop();
            SoundPlayer.Stop();

            EventArgs soundEndedEvent = new EventArgs();
            OnNotifySoundEnded(soundEndedEvent);

            resetOnNextPlay = true;
        }

        public void PauseSound()
        {
            SoundPlayerTimer.Stop();
            SoundPlayer.Pause();

            resetOnNextPlay = false;
        }


        public void PlaySoundFromStart()
        {
            if (SoundPlayer.CurrentState != MediaElementState.Closed || resetOnNextPlay == true)
            {
                InitializePositions();
            }

            SoundPlayerTimer.Start();
            SoundPlayer.Play();
        }

        public void PlaySoundFromCurrentPosition()
        {
            if (resetOnNextPlay == true)
            {
                InitializePositions();
            }
            SoundPlayerTimer.Start();
            SoundPlayer.Play();
        }

        private void HandleTap()
        {
            if (SourceSound.PauseOnTap)
            {
                if (SoundPlayer.CurrentState != MediaElementState.Playing)
                {
                    PlaySoundFromCurrentPosition();
                }
                else
                {
                    PauseSound();
                }
            }
            else
            {
                PlaySoundFromStart();
            }
        }

        private void InfoPanel_Tapped(object sender, TappedRoutedEventArgs e)
        {
            HandleTap();
        }

        private void EditButtonFlyout_Closed(object sender, object e)
        {
            if(SourceSound.StartSeconds != TempStartSeconds || SourceSound.EndSeconds != TempEndSeconds)
            {
                SourceSound.StartSeconds = TempStartSeconds;
                SourceSound.EndSeconds = TempEndSeconds;

                InitializePositions();
                if(SourceSound != null)
                {
                    SourceSound.ReadyToSaveSound();
                }
            }
        }

        private void SoundPlayer_CurrentStateChanged(object sender, RoutedEventArgs e)
        {
            if(SoundPlayer.CurrentState == MediaElementState.Stopped)
            {
                InitializePositions();
            }
        }

        private void EditButtonFlyout_Opening(object sender, object e)
        {
            TempStartSeconds = SourceSound.StartSeconds;
            TempEndSeconds = SourceSound.EndSeconds;
        }

        private void EndSecondsSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            // Did we try to set the end point before the start?
            if (EndSecondsSlider.Value < (StartSecondsSlider.Value + MinimumSoundDurationInSeconds))
            {
                // Is the start slider too close to the end to set the end point effectively?
                if (StartSecondsSlider.Value > (SoundPlayer.NaturalDuration.TimeSpan.TotalSeconds - MinimumSoundDurationInSeconds))
                {
                    // Set the end point all the way to the end
                    EndSecondsSlider.Value = SoundPlayer.NaturalDuration.TimeSpan.TotalSeconds;

                    // Back off the start point
                    StartSecondsSlider.Value = SoundPlayer.NaturalDuration.TimeSpan.TotalSeconds - MinimumSoundDurationInSeconds;
                }
                else
                {
                    EndSecondsSlider.Value = StartSecondsSlider.Value + MinimumSoundDurationInSeconds;
                }
            }
        }

        private void StartSecondsSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            // Did we try to set the start point after the end?
            if (StartSecondsSlider.Value > (EndSecondsSlider.Value - MinimumSoundDurationInSeconds))
            {
                // Is the end slider too close to the start to set the end point effectively?
                if (EndSecondsSlider.Value < MinimumSoundDurationInSeconds)
                {
                    // Set the end point all the way to the beginning
                    StartSecondsSlider.Value = 0.0;

                    // Back off the start point
                    EndSecondsSlider.Value = MinimumSoundDurationInSeconds;
                }
                else
                {
                    StartSecondsSlider.Value = EndSecondsSlider.Value - MinimumSoundDurationInSeconds;
                }
            }
        }

        private void DeleteSoundButton_Click(object sender, RoutedEventArgs e)
        {
            this.SourceSound.Group.Items.Remove(this.SourceSound);
        }
    }
}
