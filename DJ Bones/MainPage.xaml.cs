using SoundLibrary;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;
using Tweetinvi.Models;
using Windows.ApplicationModel.Resources.Core;
using Windows.Devices.Enumeration;
using Windows.Devices.Midi;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Globalization;
using Windows.Media.SpeechRecognition;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Provider;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;



// The Blank Page item template is documented at https://go.microsoft.com/fwlink/?LinkId=402352&clcid=0x409

namespace DJ_Bones
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class MainPage : Page
    {
        private const double TIMER_INTERVAL = 250; // value is milliseconds and denotes the timer interval

        private const double MAX_SHORT_DISTANCE_FEET = 3;
        private const double MAX_MEDIUM_DISTANCE_FEET = 8;
        private const double MAX_LONG_DISTANCE_FEET = 15;
        private const double MAX_LONG_DISTANCE_INCHES = 180;

        private const int MAX_SOUND_PLAYING_FREQUENCY = 5;
        private const int MAX_TWITTER_SOUND_PLAYING_FREQUENCY = 5;
        private const int MAX_SPEECH_SOUND_PLAYING_FREQUENCY = 5;

        private DispatcherTimer NextSoundAvailableTimer;

        private MediaElementState activeSoundState = MediaElementState.Closed;
        private DateTime lastSoundFinishedAt = new DateTime(1, 1, 1);

        MidiDeviceWatcher inputDeviceWatcher;
        MidiDeviceWatcher outputDeviceWatcher;

        MidiInPort midiInPort;
        IMidiOutPort midiOutPort;

        private SoundsDataSource monsterSoundsViewModel = new SoundsDataSource();

        public SoundsDataSource MonsterSoundsViewModel
        {
            get { return this.monsterSoundsViewModel; }
        }

        public MainPage()
        {
            this.InitializeComponent();

            this.NextSoundAvailableTimer = new DispatcherTimer();
            this.NextSoundAvailableTimer.Interval = TimeSpan.FromMilliseconds(250);
            this.NextSoundAvailableTimer.Tick += NextSoundAvailableTimer_Tick;

            this.NextSoundProgressBar.Maximum = MAX_SOUND_PLAYING_FREQUENCY;
            this.NextSoundProgressBar.Value = MAX_SOUND_PLAYING_FREQUENCY;

            inputDeviceWatcher = new MidiDeviceWatcher(MidiInPort.GetDeviceSelector(), midiInPortListBox, Dispatcher);

            inputDeviceWatcher.StartWatcher();

            outputDeviceWatcher = new MidiDeviceWatcher(MidiOutPort.GetDeviceSelector(), midiOutPortListBox, Dispatcher);

            outputDeviceWatcher.StartWatcher();


            //InitializeSpeechSynthesizer();
            //InitializeHardware();

            isListening = false;
        }

        private async void InitializeSound(string uniqueId, string title, SoundGroup targetGroup, string uriPath)
        {
            SoundFile newSound = new SoundFile(uniqueId, title, targetGroup, await StorageFile.GetFileFromApplicationUriAsync(new Uri(uriPath)), 0.0, -1.0);
            targetGroup.Items.Add(newSound);
            this.itemGridView.UpdateLayout();
            newSound.LoadSound();
            AddReadyToSaveHandlerToSound(newSound);
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            await LoadDataFiles();
            /*
            InitializeTwitter();

            if (twitterStream != null)
            {
                this.twitterStream.StartMatchingAllConditionsAsync();
            }
            */

            // Prompt the user for permission to access the microphone. This request will only happen
            // once, it will not re-prompt if the user rejects the permission.
            bool permissionGained = await AudioCapturePermissions.RequestMicrophonePermission();
            if (permissionGained)
            {
                SpeechRecognitionToggleSwitch.IsEnabled = true;

                // Initialize resource map to retrieve localized speech strings.
                Windows.Globalization.Language speechLanguage = SpeechRecognizer.SystemSpeechLanguage;
                string langTag = speechLanguage.LanguageTag;
                speechContext = ResourceContext.GetForCurrentView();
                speechContext.Languages = new string[] { langTag };

                speechResourceMap = ResourceManager.Current.MainResourceMap.GetSubtree("LocalizationSpeechResources");

                PopulateLanguageDropdown();
                await InitializeRecognizer(SpeechRecognizer.SystemSpeechLanguage);
            }
            else
            {
                this.resultTextBlock.Visibility = Visibility.Visible;
                this.resultTextBlock.Text = "Permission to access capture resources was not given by the user, reset the application setting in Settings->Privacy->Microphone.";
                SpeechRecognitionToggleSwitch.IsEnabled = false;
                cbLanguageSelection.IsEnabled = false;
            }
        }

        /// <summary>
        /// Upon leaving, clean up the speech recognizer. Ensure we aren't still listening, and disable the event 
        /// handlers to prevent leaks.
        /// </summary>
        /// <param name="e">Unused navigation parameters.</param>
        protected async override void OnNavigatedFrom(NavigationEventArgs e)
        {
            if (this.speechRecognizer != null)
            {
                if (isListening)
                {
                    await this.speechRecognizer.ContinuousRecognitionSession.CancelAsync();
                    isListening = false;
                }
                heardYouSayTextBlock.Visibility = resultTextBlock.Visibility = Visibility.Collapsed;

                speechRecognizer.ContinuousRecognitionSession.Completed -= ContinuousRecognitionSession_Completed;
                speechRecognizer.ContinuousRecognitionSession.ResultGenerated -= ContinuousRecognitionSession_ResultGenerated;
                speechRecognizer.StateChanged -= SpeechRecognizer_StateChanged;

                this.speechRecognizer.Dispose();
                this.speechRecognizer = null;
            }

            inputDeviceWatcher.StopWatcher();
            inputDeviceWatcher = null;

            outputDeviceWatcher.StopWatcher();
            outputDeviceWatcher = null;

            midiInPort.MessageReceived -= MidiInPort_MessageReceived;
            midiInPort.Dispose();
            midiInPort = null;

            midiOutPort.Dispose();
            midiOutPort = null;
        }

        private void ResetDefaultSounds()
        {
            //SetUpSensorSounds();
            //SetUpTwitterSounds();
            SetUpSpeechRecognitionSounds();

            // Also set up the default keys these won't be in the GitHub repo so contributors will have to generate their own and put them in the resource file.
            ResourceMap twitterResourceMap = ResourceManager.Current.MainResourceMap.GetSubtree("TwitterKeys");

            Windows.Globalization.Language speechLanguage = SpeechRecognizer.SystemSpeechLanguage;
            string langTag = speechLanguage.LanguageTag;

            ResourceContext twitterContext = ResourceContext.GetForCurrentView();
            twitterContext.Languages = new string[] { langTag };

            MonsterSoundsViewModel.ConsumerKey = twitterResourceMap.GetValue("TwitterConsumerKey", twitterContext).ValueAsString;
            MonsterSoundsViewModel.ConsumerSecret = twitterResourceMap.GetValue("TwitterConsumerSecret", twitterContext).ValueAsString;
            MonsterSoundsViewModel.AccessToken = twitterResourceMap.GetValue("TwitterAccessToken", twitterContext).ValueAsString;
            MonsterSoundsViewModel.AccessTokenSecret = twitterResourceMap.GetValue("TwitterAccessTokenSecret", twitterContext).ValueAsString;
        }

        private void PlayRandomSoundFromGroupIfReady(SoundGroup targetGroup)
        {
            int numberOfSounds = targetGroup.Items.Count;
            Random whichSound = new Random();

            SoundFile soundToPlay = targetGroup.Items[whichSound.Next(numberOfSounds)];

            PlaySoundIfReady(soundToPlay);
        }

        private void PlaySoundIfReady(SoundFile soundToPlay)
        {
            if (this.activeSoundState != MediaElementState.Playing)
            {
                TimeSpan howLong = DateTime.Now - this.lastSoundFinishedAt;
                if (howLong.TotalSeconds < MAX_SOUND_PLAYING_FREQUENCY)
                {
                    AudioStateTextBlock.Text = "Not enough time has passed... " + howLong.TotalSeconds.ToString() + " seconds since last sound.";
                }
                else
                {
                    if (soundToPlay != null)
                    {
                        if (soundToPlay.ReadyToPlayFile)
                        {
                            this.NextSoundAvailableTimer.Stop();
                            this.NextSoundProgressBar.Value = 0.0;

                            string stateText = "";
                            if (soundToPlay.Group != null)
                            {
                                stateText += "Group: " + soundToPlay.Group.Title + " ";
                            }

                            stateText += "Sound: " + soundToPlay.Title;
                            AudioStateTextBlock.Text = stateText;

                            this.activeSoundState = MediaElementState.Playing;
                            soundToPlay.PlaySoundFromStart();
                        }
                    }
                    else
                    {
                        ErrorTextBlock.Text = "Couldn't retrieve sound!";
                    }
                }
            }
        }

        private void ActiveSound_CurrentSoundEnded(object sender, EventArgs e)
        {
            this.lastSoundFinishedAt = DateTime.Now;
            this.activeSoundState = MediaElementState.Stopped;
            this.NextSoundAvailableTimer.Start();
            this.NextSoundProgressBar.Value = 0.0;
        }

        private void NextSoundAvailableTimer_Tick(object sender, object e)
        {
            TimeSpan howLong = DateTime.Now - this.lastSoundFinishedAt;
            if (howLong.TotalSeconds <= MAX_SOUND_PLAYING_FREQUENCY)
            {
                //this.NextSoundProgressBar.Value = MAX_SOUND_PLAYING_FREQUENCY - howLong.TotalSeconds;
                this.NextSoundProgressBar.Value = howLong.TotalSeconds;
            }
            else
            {
                this.NextSoundAvailableTimer.Stop();
            }
        }

        private void GroupNameEditTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox targetTextBox)
            {
                SoundGroup sg = targetTextBox.DataContext as SoundGroup;
                if (!string.IsNullOrEmpty(targetTextBox.Text))
                {
                    SoundGroup existingGroup = MonsterSoundsViewModel.GetGroup(targetTextBox.Text);
                    if (existingGroup == null || existingGroup == sg)
                    {
                        sg.OkayToSaveGroupName = true;
                    }
                    else
                    {
                        sg.OkayToSaveGroupName = false;
                        sg.GroupNameErrorString = "There's already a group with that name, pick something else.";
                    }
                }
                else
                {
                    sg.OkayToSaveGroupName = false;
                    sg.GroupNameErrorString = "Your group needs a name.";
                }
            }
        }

        private async void AddSoundsToGroupButton_Click(object sender, RoutedEventArgs e)
        {
            FileOpenPicker openPicker = new FileOpenPicker();
            openPicker.ViewMode = PickerViewMode.List;
            openPicker.SuggestedStartLocation = PickerLocationId.MusicLibrary;
            openPicker.FileTypeFilter.Add(".mp3");
            openPicker.FileTypeFilter.Add(".wma");
            openPicker.FileTypeFilter.Add(".wav");
            openPicker.FileTypeFilter.Add(".m4a");

            IReadOnlyList<StorageFile> files = await openPicker.PickMultipleFilesAsync();
            if (files != null && files.Count > 0)
            {
                SoundGroup thisGroup = ((Button)sender).DataContext as SoundGroup;
                foreach (StorageFile sFile in files)
                {
                    string uniqueId = thisGroup.Title + sFile.Name;
                    if (!thisGroup.HasItem(uniqueId))
                    {
                        SoundFile newSound = new SoundFile(uniqueId, sFile.DisplayName, thisGroup, sFile, 0, 0);
                        // Add to the group first and update the layout so that the data binding creates the UI element that will listen for the load event and hook up the player.
                        thisGroup.Items.Add(newSound);
                        this.itemGridView.UpdateLayout();
                        newSound.LoadSound();
                        AddReadyToSaveHandlerToSound(newSound);
                        var listToken = Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList.Add(sFile);
                    }
                }

                await SaveDataFiles();
            }
        }

        private async void DeleteGroupButton_Click(object sender, RoutedEventArgs e)
        {
            Button soundGroupButton = e.OriginalSource as Button;
            SoundGroup sg = soundGroupButton.DataContext as SoundGroup;
            MonsterSoundsViewModel.Groups.Remove(sg);
            await SaveDataFiles();
        }

        void AddReadyToSaveHandlerToSound(SoundFile sound)
        {
            if (!sound.AmIRegisteredToSave(this))
            {
                sound.ReadyToSave += SoundFile_ReadyToSave;
            }
        }

        void AddSoundRemovedHandlerToGroup(SoundGroup group)
        {
            if (!group.AmIRegisteredForSoundRemoved(this))
            {
                group.SoundRemoved += SoundGroup_SoundRemoved;
            }
        }
        void AddHandlersToSoundsAndGroups()
        {
            foreach (SoundGroup g in MonsterSoundsViewModel.Groups)
            {
                AddSoundRemovedHandlerToGroup(g);
                foreach (SoundFile f in g.Items)
                {
                    AddReadyToSaveHandlerToSound(f);
                }
            }

            foreach (SoundGroup g in MonsterSoundsViewModel.Soundtrack)
            {
                AddSoundRemovedHandlerToGroup(g);
                foreach (SoundFile f in g.Items)
                {
                    AddReadyToSaveHandlerToSound(f);
                }
            }
        }

        async void SoundFile_ReadyToSave(object sender, EventArgs e)
        {
            await SaveDataFiles();
        }

        async void SoundGroup_SoundRemoved(object sender, EventArgs e)
        {
            await SaveDataFiles();
        }

        async Task LoadDataFiles()
        {
            if (await Windows.Storage.ApplicationData.Current.LocalFolder.TryGetItemAsync(SoundsDataSource.CombinedSoundsFileName) is StorageFile combinedDataFile)
            {
                XmlSerializer serializer = new XmlSerializer(typeof(SoundsDataSource));
                System.IO.Stream readerStream = await combinedDataFile.OpenStreamForReadAsync();
                XmlReaderSettings readerSettings = new XmlReaderSettings();
                readerSettings.Async = false;
                readerSettings.CloseInput = true;
                XmlReader inputFileReader = XmlReader.Create(readerStream, readerSettings);
                this.monsterSoundsViewModel = serializer.Deserialize(inputFileReader) as SoundsDataSource;
                groupedItemsViewSource.Source = MonsterSoundsViewModel.Groups;
                await this.MonsterSoundsViewModel.RestoreAllFileReferences();
                AddHandlersToSoundsAndGroups();
                
            }
            else
            {
                ResetDefaultSounds();
                groupedItemsViewSource.Source = MonsterSoundsViewModel.Groups;
                await SaveDataFiles();
            }
        }

        private async Task SaveDataFiles()
        {
            StorageFile outputFile = await Windows.Storage.ApplicationData.Current.LocalFolder.CreateFileAsync(SoundsDataSource.CombinedSoundsFileName, CreationCollisionOption.ReplaceExisting);

            // Prevent updates to the remote version of the file until we finish making changes and call CompleteUpdatesAsync.
            CachedFileManager.DeferUpdates(outputFile);
            // write to file
            string fileListString = string.Empty;

            XmlSerializer serializer = new XmlSerializer(typeof(SoundsDataSource));

            System.IO.Stream writerStream = await outputFile.OpenStreamForWriteAsync();
            using (TextWriter writer = new StreamWriter(writerStream))
            {
                serializer.Serialize(writer, this.monsterSoundsViewModel);
                writer.Flush();
            }

            // Let Windows know that we're finished changing the file so the other app can update the remote version of the file.
            // Completing updates may require Windows to ask for user input.
            FileUpdateStatus status = await CachedFileManager.CompleteUpdatesAsync(outputFile);
        }

        private async void OkGroupNameChangeButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button okButton)
            {
                SoundGroup sg = okButton.DataContext as SoundGroup;
                sg.Title = sg.ValidationTitle;
                await SaveDataFiles();
            }
        }

        private void CancelGroupNameChangeButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button cancelButton)
            {
                SoundGroup sg = cancelButton.DataContext as SoundGroup;
                sg.ValidationTitle = sg.Title;
            }
        }

        private void EditDurationsToggleSwitch_Checked(object sender, RoutedEventArgs e)
        {
            MonsterSoundsViewModel.EnableEditMode();
        }

        private void EditDurationsToggleSwitch_Unchecked(object sender, RoutedEventArgs e)
        {
            MonsterSoundsViewModel.DisableEditMode();
        }

        /// <summary>
        /// Invoked when a group header is clicked.
        /// </summary>
        /// <param name="sender">The Button used as a group header for the selected group.</param>
        /// <param name="e">Event data that describes how the click was initiated.</param>
        void AppBar_Header_Click(object sender, ItemClickEventArgs e)
        {
            this.itemGridView.ScrollIntoView(e.ClickedItem, ScrollIntoViewAlignment.Leading);
        }

        private async void CreateGroupButton_Click(object sender, RoutedEventArgs e)
        {
            double.TryParse(GroupMinDistanceTextBox.Text, out double minDist);
            double.TryParse(GroupMaxDistanceTextBox.Text, out double maxDist);

            var newGroup = new SoundGroup(GroupNameTextBox.Text, GroupNameTextBox.Text, minDist, maxDist);
            MonsterSoundsViewModel.Groups.Add(newGroup);

            NewGroupButtonAppBar.Flyout.Hide();
            await SaveDataFiles();
        }

        private void GroupNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(GroupNameTextBox.Text) && MonsterSoundsViewModel.GetGroup(GroupNameTextBox.Text) == null)
            {
                CreateGroupButton.IsEnabled = true;
                GroupNameErrorTextBlock.Text = string.Empty;
            }
            else
            {
                CreateGroupButton.IsEnabled = false;
                if (string.IsNullOrEmpty(GroupNameTextBox.Text))
                {
                    GroupNameErrorTextBlock.Text = "Your group needs a name.";
                }
                else if (MonsterSoundsViewModel.GetGroup(GroupNameTextBox.Text) != null)
                {
                    GroupNameErrorTextBlock.Text = "There's already a group with that name, pick something else.";
                }
            }
        }

        private void StopSoundsButton_Click(object sender, RoutedEventArgs e)
        {
            StopAllSounds();
        }

        private void ClearSoundsButton_Click(object sender, RoutedEventArgs e)
        {
            StopAllSounds();
            MonsterSoundsViewModel.ResetGroupsToDefault();
        }

        private void StopAllSounds()
        {
            foreach (SoundGroup g in MonsterSoundsViewModel.Groups)
            {
                foreach (SoundFile f in g.Items)
                {
                    f.StopSound();
                }
            }

            foreach (SoundGroup g in MonsterSoundsViewModel.Soundtrack)
            {
                foreach (SoundFile f in g.Items)
                {
                    f.StopSound();
                }
            }
        }

        private async void TokenFlyoutOkButton_Click(object sender, RoutedEventArgs e)
        {
            await SaveDataFiles();
            //TokenFlyout.Hide();
        }

        private void ShowVideoButtonAppBar_Click(object sender, RoutedEventArgs e)
        {
            spookyVideoPlayer.Visibility = Visibility.Visible;
            mainUIPanel.Visibility = Visibility.Collapsed;
        }

        private async Task EnumerateMidiInputDevices()
        {
            // Find all input MIDI devices
            string midiInputQueryString = MidiInPort.GetDeviceSelector();
            DeviceInformationCollection midiInputDevices = await DeviceInformation.FindAllAsync(midiInputQueryString);

            midiInPortListBox.Items.Clear();

            // Return if no external devices are connected
            if (midiInputDevices.Count == 0)
            {
                this.midiInPortListBox.Items.Add("No MIDI input devices found!");
                this.midiInPortListBox.IsEnabled = false;
                return;
            }

            // Else, add each connected input device to the list
            foreach (DeviceInformation deviceInfo in midiInputDevices)
            {
                this.midiInPortListBox.Items.Add(deviceInfo.Name);
            }
            this.midiInPortListBox.IsEnabled = true;
        }

        private async Task EnumerateMidiOutputDevices()
        {
            // Find all output MIDI devices
            string midiOutportQueryString = MidiOutPort.GetDeviceSelector();
            DeviceInformationCollection midiOutputDevices = await DeviceInformation.FindAllAsync(midiOutportQueryString);

            midiOutPortListBox.Items.Clear();

            // Return if no external devices are connected
            if (midiOutputDevices.Count == 0)
            {
                this.midiOutPortListBox.Items.Add("No MIDI output devices found!");
                this.midiOutPortListBox.IsEnabled = false;
                return;
            }

            // Else, add each connected input device to the list
            foreach (DeviceInformation deviceInfo in midiOutputDevices)
            {
                this.midiOutPortListBox.Items.Add(deviceInfo.Name);
            }
            this.midiOutPortListBox.IsEnabled = true;
        }

        private async void midiInPortListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var deviceInformationCollection = inputDeviceWatcher.DeviceInformationCollection;

            if (deviceInformationCollection == null || deviceInformationCollection.Count == 0)
            {
                return;
            }

            DeviceInformation devInfo = deviceInformationCollection[midiInPortListBox.SelectedIndex];

            if (devInfo == null)
            {
                return;
            }

            midiInPort = await MidiInPort.FromIdAsync(devInfo.Id);

            if (midiInPort == null)
            {
                System.Diagnostics.Debug.WriteLine("Unable to create MidiInPort from input device");
                return;
            }
            midiInPort.MessageReceived += MidiInPort_MessageReceived;
        }

        private async void MidiInPort_MessageReceived(MidiInPort sender, MidiMessageReceivedEventArgs args)
        {
            IMidiMessage receivedMidiMessage = args.Message;

            System.Diagnostics.Debug.WriteLine(receivedMidiMessage.Timestamp.ToString());

            if (receivedMidiMessage.Type == MidiMessageType.NoteOn)
            {
                System.Diagnostics.Debug.WriteLine(((MidiNoteOnMessage)receivedMidiMessage).Channel);
                System.Diagnostics.Debug.WriteLine(((MidiNoteOnMessage)receivedMidiMessage).Note);
                System.Diagnostics.Debug.WriteLine(((MidiNoteOnMessage)receivedMidiMessage).Velocity);
            }

            if (receivedMidiMessage.Type != MidiMessageType.TimingClock)
            {
                await Dispatcher.RunAsync(CoreDispatcherPriority.High, () =>
                {
                    //midiReceivedMessagesTextBlock.Text += "\n" + receivedMidiMessage.Type.ToString();
                });
            }
        }

        private async void midiOutPortListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var deviceInformationCollection = outputDeviceWatcher.DeviceInformationCollection;

            if (deviceInformationCollection == null)
            {
                return;
            }

            DeviceInformation devInfo = deviceInformationCollection[midiOutPortListBox.SelectedIndex];

            if (devInfo == null)
            {
                return;
            }

            midiOutPort = await MidiOutPort.FromIdAsync(devInfo.Id);

            if (midiOutPort == null)
            {
                System.Diagnostics.Debug.WriteLine("Unable to create MidiOutPort from output device");
                return;
            }

        }

        private void StartMidiDevice()
        {
            if (midiOutPort != null)
            {
                IMidiMessage midiMessageToSend = new MidiStartMessage();
                midiOutPort.SendMessage(midiMessageToSend);
            }
        }

        private void StopMidiDevice()
        {
            if (midiOutPort != null)
            {
                IMidiMessage midiMessageToSend = new MidiStopMessage();
                midiOutPort.SendMessage(midiMessageToSend);
            }
        }

        private void startMidiDeviceButton_Click(object sender, RoutedEventArgs e)
        {
            StartMidiDevice();
        }

        private void stopMidiDeviceButton_Click(object sender, RoutedEventArgs e)
        {
            StopMidiDevice();
        }

        private async void scanForDevicesButton_Click(object sender, RoutedEventArgs e)
        {
            await EnumerateMidiInputDevices();
            await EnumerateMidiOutputDevices();
        }

        private async void ResetDefaultSoundsButtonAppBar_Click(object sender, RoutedEventArgs e)
        {
            StopAllSounds();
            MonsterSoundsViewModel.ResetGroupsToDefault();

            ResetDefaultSounds();
            groupedItemsViewSource.Source = MonsterSoundsViewModel.Groups;
            await SaveDataFiles();
        }

        private async void DefaultNewGroupButtonAppBar_Click(object sender, RoutedEventArgs e)
        {
            var newGroup = new SoundGroup("New Group", "New Group", 0.0, 0.0);
            MonsterSoundsViewModel.Groups.Add(newGroup);

            await SaveDataFiles();
        }
    }
}
