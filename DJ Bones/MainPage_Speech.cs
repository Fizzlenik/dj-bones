using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using SoundLibrary;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.ApplicationModel.Resources.Core;
using Windows.Globalization;
using Windows.Media.SpeechRecognition;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using static System.Net.Mime.MediaTypeNames;

namespace DJ_Bones
{
    public sealed partial class MainPage : Page
    {
        // The speech recognizer used throughout this sample.
        private Windows.Media.SpeechRecognition.SpeechRecognizer speechRecognizer;

        /// <summary>
        /// the HResult 0x8004503a typically represents the case where a recognizer for a particular language cannot
        /// be found. This may occur if the language is installed, but the speech pack for that language is not.
        /// See Settings -> Time & Language -> Region & Language -> *Language* -> Options -> Speech Language Options.
        /// </summary>
        private static uint HResultRecognizerNotFound = 0x8004503a;

        private ResourceContext speechContext;
        private ResourceMap speechResourceMap;

        private bool isPopulatingLanguages = false;

        // Keep track of whether the continuous recognizer is currently running, so it can be cleaned up appropriately.
        private bool isListening;

        private String TextToSpeak {  get; set; }

        //SpeechSynthesizer SpeechSynth { get; set; }

        //static string speechKey = Environment.GetEnvironmentVariable("SPEECH_KEY");
        //static string speechRegion = Environment.GetEnvironmentVariable("SPEECH_REGION");

        /// <summary>
        /// Look up the supported languages for this speech recognition scenario, 
        /// that are installed on this machine, and populate a dropdown with a list.
        /// </summary>
        private void PopulateLanguageDropdown()
        {
            // disable the callback so we don't accidentally trigger initialization of the recognizer
            // while initialization is already in progress.
            isPopulatingLanguages = true;

            Language defaultLanguage = Windows.Media.SpeechRecognition.SpeechRecognizer.SystemSpeechLanguage;
            IEnumerable<Language> supportedLanguages = Windows.Media.SpeechRecognition.SpeechRecognizer.SupportedGrammarLanguages;
            foreach (Language lang in supportedLanguages)
            {
                ComboBoxItem item = new ComboBoxItem();
                item.Tag = lang;
                item.Content = lang.DisplayName;

                cbLanguageSelection.Items.Add(item);
                if (lang.LanguageTag == defaultLanguage.LanguageTag)
                {
                    item.IsSelected = true;
                    cbLanguageSelection.SelectedItem = item;
                }
            }

            isPopulatingLanguages = false;
        }

        /// <summary>
        /// When a user changes the speech recognition language, trigger re-initialization of the 
        /// speech engine with that language, and change any speech-specific UI assets.
        /// </summary>
        /// <param name="sender">Ignored</param>
        /// <param name="e">Ignored</param>
        private async void cbLanguageSelection_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isPopulatingLanguages)
            {
                return;
            }

            ComboBoxItem item = (ComboBoxItem)(cbLanguageSelection.SelectedItem);
            Language newLanguage = (Language)item.Tag;
            if (speechRecognizer != null)
            {
                if (speechRecognizer.CurrentLanguage == newLanguage)
                {
                    return;
                }
            }

            // trigger cleanup and re-initialization of speech.
            try
            {
                // update the context for resource lookup
                speechContext.Languages = new string[] { newLanguage.LanguageTag };

                await InitializeRecognizer(newLanguage);
            }
            catch (Exception exception)
            {
                var messageDialog = new Windows.UI.Popups.MessageDialog(exception.Message, "Exception");
                await messageDialog.ShowAsync();
            }
        }

        /// <summary>
        /// Initialize Speech Recognizer and compile constraints.
        /// </summary>
        /// <param name="recognizerLanguage">Language to use for the speech recognizer</param>
        /// <returns>Awaitable task.</returns>
        private async Task InitializeRecognizer(Language recognizerLanguage)
        {
            if (speechRecognizer != null)
            {
                // cleanup prior to re-initializing this scenario.
                speechRecognizer.StateChanged -= SpeechRecognizer_StateChanged;
                speechRecognizer.ContinuousRecognitionSession.Completed -= ContinuousRecognitionSession_Completed;
                speechRecognizer.ContinuousRecognitionSession.ResultGenerated -= ContinuousRecognitionSession_ResultGenerated;

                this.speechRecognizer.Dispose();
                this.speechRecognizer = null;
            }

            try
            {
                this.speechRecognizer = new Windows.Media.SpeechRecognition.SpeechRecognizer(recognizerLanguage);

                // Provide feedback to the user about the state of the recognizer. This can be used to provide visual feedback in the form
                // of an audio indicator to help the user understand whether they're being heard.
                speechRecognizer.StateChanged += SpeechRecognizer_StateChanged;

                // Build a command-list grammar. Commands should ideally be drawn from a resource file for localization, and 
                // be grouped into tags for alternate forms of the same command.
                speechRecognizer.Constraints.Add(
                    new SpeechRecognitionListConstraint(
                        new List<string>()
                        {
                        speechResourceMap.GetValue("ListGrammarBoo", speechContext).ValueAsString
                        }, "boo"));

                speechRecognizer.Constraints.Add(
                    new SpeechRecognitionListConstraint(
                        new List<string>()
                        {
                        speechResourceMap.GetValue("ListGrammarHappyHalloween", speechContext).ValueAsString
                        }, "HappyHalloween"));

                speechRecognizer.Constraints.Add(
                    new SpeechRecognitionListConstraint(
                        new List<string>()
                        {
                        speechResourceMap.GetValue("ListGrammarTrickOrTreat", speechContext).ValueAsString,
                        speechResourceMap.GetValue("ListGrammarTrickRTreat", speechContext).ValueAsString
                        }, "TrickOrTreat"));

                speechRecognizer.Constraints.Add(
                    new SpeechRecognitionListConstraint(
                        new List<string>()
                        {
                        speechResourceMap.GetValue("ListGrammarCat", speechContext).ValueAsString,
                        speechResourceMap.GetValue("ListGrammarMeow", speechContext).ValueAsString
                        }, "Cat"));

                speechRecognizer.Constraints.Add(
                    new SpeechRecognitionListConstraint(
                        new List<string>()
                        {
                        speechResourceMap.GetValue("ListGrammarHello", speechContext).ValueAsString
                        }, "HelloChildren"));

                speechRecognizer.Constraints.Add(
                    new SpeechRecognitionListConstraint(
                        new List<string>()
                        {
                        speechResourceMap.GetValue("ListGrammarHitIt", speechContext).ValueAsString
                        }, "HitIt"));

                speechRecognizer.Constraints.Add(
                    new SpeechRecognitionListConstraint(
                        new List<string>()
                        {
                        speechResourceMap.GetValue("ListGrammarDJBones", speechContext).ValueAsString
                        }, "DJBones"));

                speechRecognizer.Constraints.Add(
                    new SpeechRecognitionListConstraint(
                        new List<string>()
                        {
                        speechResourceMap.GetValue("ListGrammarStop", speechContext).ValueAsString
                        }, "Stop"));


                SpeechRecognitionCompilationResult result = await speechRecognizer.CompileConstraintsAsync();
                if (result.Status != SpeechRecognitionResultStatus.Success)
                {
                    // Disable the recognition buttons.
                    SpeechRecognitionToggleSwitch.IsEnabled = false;

                    // Let the user know that the grammar didn't compile properly.
                    resultTextBlock.Visibility = Visibility.Visible;
                    resultTextBlock.Text = "Unable to compile grammar.";
                }
                else
                {
                    SpeechRecognitionToggleSwitch.IsEnabled = true;
                    await StartRecognition();

                    // Handle continuous recognition events. Completed fires when various error states occur. ResultGenerated fires when
                    // some recognized phrases occur, or the garbage rule is hit.
                    speechRecognizer.ContinuousRecognitionSession.Completed += ContinuousRecognitionSession_Completed;
                    speechRecognizer.ContinuousRecognitionSession.ResultGenerated += ContinuousRecognitionSession_ResultGenerated;
                }
            }
            catch (Exception ex)
            {
                if ((uint)ex.HResult == HResultRecognizerNotFound)
                {
                    SpeechRecognitionToggleSwitch.IsEnabled = false;

                    resultTextBlock.Visibility = Visibility.Visible;
                    resultTextBlock.Text = "Speech Language pack for selected language not installed.";
                }
                else
                {
                    var messageDialog = new Windows.UI.Popups.MessageDialog(ex.Message, "Exception");
                    await messageDialog.ShowAsync();
                }
            }

        }

        /// <summary>
        /// Handle events fired when error conditions occur, such as the microphone becoming unavailable, or if
        /// some transient issues occur.
        /// </summary>
        /// <param name="sender">The continuous recognition session</param>
        /// <param name="args">The state of the recognizer</param>
        private async void ContinuousRecognitionSession_Completed(SpeechContinuousRecognitionSession sender, SpeechContinuousRecognitionCompletedEventArgs args)
        {
            if (args.Status != SpeechRecognitionResultStatus.Success)
            {
                if(args.Status == SpeechRecognitionResultStatus.PauseLimitExceeded || args.Status == SpeechRecognitionResultStatus.TimeoutExceeded)
                {
                    await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
                    {
                        NotifyUser("Continuous Recognition Completed: " + args.Status.ToString(), NotifyType.StatusMessage);
                        cbLanguageSelection.IsEnabled = true;
                        isListening = false;
                        await StartRecognition();
                    });
                }
                else
                {
                    await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                    {
                        NotifyUser("Continuous Recognition Completed: " + args.Status.ToString(), NotifyType.StatusMessage);
                        cbLanguageSelection.IsEnabled = true;
                        isListening = false;
                    });
                }
            }
        }

        /// <summary>
        /// Handle events fired when a result is generated. This may include a garbage rule that fires when general room noise
        /// or side-talk is captured (this will have a confidence of Rejected typically, but may occasionally match a rule with
        /// low confidence).
        /// </summary>
        /// <param name="sender">The Recognition session that generated this result</param>
        /// <param name="args">Details about the recognized speech</param>
        private async void ContinuousRecognitionSession_ResultGenerated(SpeechContinuousRecognitionSession sender, SpeechContinuousRecognitionResultGeneratedEventArgs args)
        {
            // The garbage rule will not have a tag associated with it, the other rules will return a string matching the tag provided
            // when generating the grammar.
            string tag = "unknown";
            if (args.Result.Constraint != null)
            {
                tag = args.Result.Constraint.Tag;
            }

            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                heardYouSayTextBlock.Visibility = Visibility.Visible;
                resultTextBlock.Visibility = Visibility.Visible;
                resultTextBlock.Text = string.Format("Heard: '{0}', (Tag: '{1}', Confidence: {2})", args.Result.Text, tag, args.Result.Confidence.ToString());

                if(tag == "TrickOrTreat")
                {
                    StartMidiDevice();
                    SoundGroup trickOrTreatSoundGroup = this.monsterSoundsViewModel.GetGroup("speechRecognitionTrickOrTreatSounds");
                    PlayRandomSoundFromGroupIfReady(trickOrTreatSoundGroup);
                }
                else if (tag == "HitIt" || tag == "DJBones")
                {
                    StartMidiDevice();
                }
                else if (tag == "Stop")
                {
                    StopMidiDevice();
                }
                else if(tag != "unknown")
                {
                    PlaySpookySoundFromSpeech(tag);
                }
            });

            // Developers may decide to use per-phrase confidence levels in order to tune the behavior of their 
            // grammar based on testing.
            /*
            if (args.Result.Confidence == SpeechRecognitionConfidence.Medium ||
                args.Result.Confidence == SpeechRecognitionConfidence.High)
            {
                await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    heardYouSayTextBlock.Visibility = Visibility.Visible;
                    resultTextBlock.Visibility = Visibility.Visible;
                    resultTextBlock.Text = string.Format("Heard: '{0}', (Tag: '{1}', Confidence: {2})", args.Result.Text, tag, args.Result.Confidence.ToString());
                    PlaySpookySoundFromSpeech(tag);
                });
            }
            else
            {
                // In some scenarios, a developer may choose to ignore giving the user feedback in this case, if speech
                // is not the primary input mechanism for the application.
                await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    heardYouSayTextBlock.Visibility = Visibility.Collapsed;
                    resultTextBlock.Visibility = Visibility.Visible;
                    resultTextBlock.Text = string.Format("Sorry, I didn't catch that. (Heard: '{0}', Tag: {1}, Confidence: {2})", args.Result.Text, tag, args.Result.Confidence.ToString());
                });
            }
            */
        }

        /// <summary>
        /// Provide feedback to the user based on whether the recognizer is receiving their voice input.
        /// </summary>
        /// <param name="sender">The recognizer that is currently running.</param>
        /// <param name="args">The current state of the recognizer.</param>
        private async void SpeechRecognizer_StateChanged(Windows.Media.SpeechRecognition.SpeechRecognizer sender, SpeechRecognizerStateChangedEventArgs args)
        {
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => {
                NotifyUser(args.State.ToString(), NotifyType.StatusMessage);
                speechStatusBlock.Text = args.State.ToString();
            });
        }

        private async Task StartRecognition()
        {
            if (speechRecognizer != null)
            {
                SpeechRecognitionToggleSwitch.IsEnabled = false;
                // The recognizer can only start listening in a continuous fashion if the recognizer is currently idle.
                // This prevents an exception from occurring.
                if (speechRecognizer.State == SpeechRecognizerState.Idle)
                {
                    try
                    {
                        await speechRecognizer.ContinuousRecognitionSession.StartAsync();
                        cbLanguageSelection.IsEnabled = false;
                        isListening = true;
                    }
                    catch (Exception ex)
                    {
                        var messageDialog = new Windows.UI.Popups.MessageDialog(ex.Message, "Exception");
                        await messageDialog.ShowAsync();
                    }
                }

                SpeechRecognitionToggleSwitch.IsEnabled = true;
            }
        }

        private async Task StopRecognition()
        {
            if (speechRecognizer != null)
            {
                SpeechRecognitionToggleSwitch.IsEnabled = false;

                isListening = false;
                cbLanguageSelection.IsEnabled = true;

                if (speechRecognizer.State != SpeechRecognizerState.Idle)
                {
                    try
                    {
                        // Cancelling recognition prevents any currently recognized speech from
                        // generating a ResultGenerated event. StopAsync() will allow the final session to 
                        // complete.
                        await speechRecognizer.ContinuousRecognitionSession.CancelAsync();
                    }
                    catch (Exception ex)
                    {
                        var messageDialog = new Windows.UI.Popups.MessageDialog(ex.Message, "Exception");
                        await messageDialog.ShowAsync();
                    }
                }

                SpeechRecognitionToggleSwitch.IsEnabled = true;
            }
        }

        private async void SpeechRecognitionToggleSwitch_Checked(object sender, RoutedEventArgs e)
        {
            await StartRecognition();
        }

        private async void SpeechRecognitionToggleSwitch_Unchecked(object sender, RoutedEventArgs e)
        {
            await StopRecognition();
        }

        private void PlaySpookySoundFromSpeech(string speechHeard)
        {
            SoundGroup speechSoundGroup = this.monsterSoundsViewModel.GetGroup("speechRecognitionSounds");
            SoundFile soundToPlay = speechSoundGroup.GetSoundById("Speech" + speechHeard);

            PlaySoundIfReady(soundToPlay);
        }

        private void SetUpSpeechRecognitionSounds()
        {
            SoundGroup speechRecognitionSounds = new SoundGroup("speechRecognitionSounds", "Speech Recognition", MAX_LONG_DISTANCE_FEET + 1.0, MAX_LONG_DISTANCE_FEET + 1.0);
            SoundGroup speechRecognitionTrickOrTreatSounds = new SoundGroup("speechRecognitionTrickOrTreatSounds", "Speech Recognition Trick Or Treat", MAX_LONG_DISTANCE_FEET + 1.0, MAX_LONG_DISTANCE_FEET + 1.0);

            MonsterSoundsViewModel.Groups.Add(speechRecognitionSounds);
            MonsterSoundsViewModel.Groups.Add(speechRecognitionTrickOrTreatSounds);

            AddSoundRemovedHandlerToGroup(speechRecognitionSounds);
            AddSoundRemovedHandlerToGroup(speechRecognitionTrickOrTreatSounds);

            InitializeSound("Speechboo", "boo", speechRecognitionSounds, "ms-appx:///Assets/Sounds/boohaha.wav");
            InitializeSound("SpeechCat", "Cat", speechRecognitionSounds, "ms-appx:///Assets/Sounds/catscrem.wav");
            InitializeSound("SpeechHelloChildren", "HelloChildren", speechRecognitionSounds, "ms-appx:///Assets/Sounds/helochil.wav");
            InitializeSound("SpeechHappyHalloween", "HappyHalloween", speechRecognitionSounds, "ms-appx:///Assets/Sounds/hpyhalwn.wav");

            InitializeSound("SpeechTrickOrTreatcackle", "cackle", speechRecognitionTrickOrTreatSounds, "ms-appx:///Assets/Sounds/cackle.wav");
            InitializeSound("SpeechTrickOrTreatGhoul", "Ghoul", speechRecognitionTrickOrTreatSounds, "ms-appx:///Assets/Sounds/ghoullaf.wav");
            InitializeSound("SpeechTrickOrTreatGoBack", "GoBack", speechRecognitionTrickOrTreatSounds, "ms-appx:///Assets/Sounds/goback2.wav");
            InitializeSound("SpeechTrickOrTreatMoan", "Moan", speechRecognitionTrickOrTreatSounds, "ms-appx:///Assets/Sounds/gostmoan.wav");
            InitializeSound("SpeechTrickOrTreatHelloChildren", "HelloChildren", speechRecognitionTrickOrTreatSounds, "ms-appx:///Assets/Sounds/helochil.wav");
            InitializeSound("SpeechTrickOrTreatWelcome", "Welcome", speechRecognitionTrickOrTreatSounds, "ms-appx:///Assets/Sounds/welcome.wav");
        }

        /// <summary>
        /// Display a message to the user.
        /// This method may be called from any thread.
        /// </summary>
        /// <param name="strMessage"></param>
        /// <param name="type"></param>
        public void NotifyUser(string strMessage, NotifyType type)
        {
            // If called from the UI thread, then update immediately.
            // Otherwise, schedule a task on the UI thread to perform the update.
            if (Dispatcher.HasThreadAccess)
            {
                UpdateStatus(strMessage, type);
            }
            else
            {
                var task = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => UpdateStatus(strMessage, type));
            }
        }

        private void UpdateStatus(string strMessage, NotifyType type)
        {
            speechStatusBlock.Text = strMessage;
        }

        private void InitializeSpeechSynthesizer()
        {
            //SpeechSynth = new SpeechSynthesizer();
            //SpeechSynth.SetOutputToDefaultAudioDevice();
            //var speechConfig = SpeechConfig.FromSubscription(speechKey, speechRegion);
            //speechConfig.SpeechSynthesisVoiceName = "en-US-JennyNeural";
            

            //SpeechSynth = new SpeechSynthesizer(speechConfig);
        }

        private async void speakTextButton_Click(object sender, RoutedEventArgs e)
        {
            /*
            if(SpeechSynth !=  null && !string.IsNullOrEmpty(textToSpeakTextBox.Text))
            {
                var speechSynthesisResult = await SpeechSynth.SpeakTextAsync(textToSpeakTextBox.Text);
                OutputSpeechSynthesisResult(speechSynthesisResult, textToSpeakTextBox.Text);
                //SpeechSynth.Speak(textToSpeakTextBox.Text);
            }
            */
        }

        static void OutputSpeechSynthesisResult(SpeechSynthesisResult speechSynthesisResult, string text)
        {
            switch (speechSynthesisResult.Reason)
            {
                case ResultReason.SynthesizingAudioCompleted:
                    Console.WriteLine($"Speech synthesized for text: [{text}]");
                    break;
                case ResultReason.Canceled:
                    var cancellation = SpeechSynthesisCancellationDetails.FromResult(speechSynthesisResult);
                    Console.WriteLine($"CANCELED: Reason={cancellation.Reason}");

                    if (cancellation.Reason == CancellationReason.Error)
                    {
                        Console.WriteLine($"CANCELED: ErrorCode={cancellation.ErrorCode}");
                        Console.WriteLine($"CANCELED: ErrorDetails=[{cancellation.ErrorDetails}]");
                        Console.WriteLine($"CANCELED: Did you set the speech resource key and region values?");
                    }
                    break;
                default:
                    break;
            }
        }
    }
}
