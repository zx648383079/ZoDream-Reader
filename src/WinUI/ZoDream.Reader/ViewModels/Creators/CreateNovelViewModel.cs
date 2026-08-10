using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.Windows.Storage.Pickers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Input;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using ZoDream.Reader.Behaviors;
using ZoDream.Reader.Controls;
using ZoDream.Reader.Converters;
using ZoDream.Reader.Dialogs;
using ZoDream.Shared.Extensions;
using ZoDream.Shared.Interfaces;
using ZoDream.Shared.Plugins.EPub;
using ZoDream.Shared.Plugins.Own;
using ZoDream.Shared.Plugins.Txt;
using ZoDream.Shared.Plugins.Umd;
using ZoDream.Shared.Text;
using ZoDream.Shared.Tokenizers;

namespace ZoDream.Reader.ViewModels
{
    public partial class CreateNovelViewModel : ObservableObject, IEditableSectionCommand, IFinderSource
    {
        
        public CreateNovelViewModel()
        {
            OpenCommand = new RelayCommand(TapOpen);
            DragCommand = new RelayCommand<IEnumerable<IStorageItem>>(TapDrag);
            SaveCommand = new RelayCommand(TapSave);
            SaveAsCommand = new RelayCommand(TapSaveAs);
            BasicCommand = new RelayCommand(TapBasic);
            CatalogCommand = new RelayCommand(TapCatalog);
            AddImageCommand = new RelayCommand(TapAddImage);

            ResetDictCommand = new RelayCommand(TapResetDict);
            CheckAllCommand = new RelayCommand(TapCheckAll);

            EditCommand = new RelayCommand<IEditableSection>(TapEdit);
            AddNewCommand = new RelayCommand<IEditableSection>(TapAddNew);
            SortCommand = new RelayCommand<DragItemsResult>(TapSort);
            MoveBottomCommand = new RelayCommand<IEditableSection>(TapMoveBottom);
            MoveDownCommand = new RelayCommand<IEditableSection>(TapMoveDown);
            MoveUpCommand = new RelayCommand<IEditableSection>(TapMoveUp);
            MoveTopCommand = new RelayCommand<IEditableSection>(TapMoveTop);
            DeleteCommand = new RelayCommand<IEditableSection>(TapDelete);

            PreviousCommand = new RelayCommand(TapPrevious);
            NextCommand = new RelayCommand(TapNext);
            UndoCommand = new RelayCommand(TapUndo);
            RedoCommand = new RelayCommand(TapRedo);
            CheckCommand = new RelayCommand(TapCheck);
            SplitCommand = new RelayCommand(TapSplit);
            JumpToCommand = new RelayCommand<WordItemViewModel>(TapJumpTo);
            CopyWordCommand = UICommand.Copy(TapCopyWord, false);
            DeleteWordCommand = UICommand.Delete(TapDeleteWord, false);

            FindCommand = new RelayCommand(TapFind);
            ReplaceCommand = new RelayCommand(TapReplace);
            RepairCommand = new RelayCommand(TapRepair);
            QuoteCommand = new RelayCommand(TapQuote);
            ConfirmFindCommand = new RelayCommand(TapConfirmFind);
            FindBackCommand = new RelayCommand(TapFindBack);
            ConfirmReplaceCommand = new RelayCommand(TapConfirmReplace);
            EnterCommand = new RelayCommand(TapEnter);


            AppendFromFileCommand = new XamlUICommand()
            {
                Label = "追加自文件",
                Description = "读取文件并合并到当前",
                IconSource = new FontIconSource()
                {
                    Glyph = "\uE7AC"
                },
                Command = new RelayCommand(TapAppendFromFile)
            };
            AppendFromPasteCommand = new XamlUICommand()
            {
                Label = "追加自剪切板",
                Description = "从剪切板读取内容并合并到当前",
                IconSource = new FontIconSource()
                {
                    Glyph = "\uE413"
                },
                Command = new RelayCommand(TapAppendFromPaste)
            };

            WordProofreadCommand = new XamlUICommand()
            {
                Label = "字词修复",
                Description = "对一些词语错误进行修复",
                IconSource = new FontIconSource()
                {
                    Glyph = "\uE8C1"
                },
                Command = new RelayCommand(TapWordProofread)
            };
            FormatProofreadCommand = new XamlUICommand()
            {
                Label = "格式修复",
                Description = "对段落错误、标点错误进行修复",
                IconSource = new FontIconSource()
                {
                    Glyph = "\uEA37"
                },
                Command = new RelayCommand(TapFormatProofread)
            };
            JumpToWrongCommand = new XamlUICommand()
            {
                Label = "下一个错误",
                Description = "跳转到下一个错误章节",
                IconSource = new FontIconSource()
                {
                    Glyph = "\uE8D1"
                },
                Command = new RelayCommand(TapJumpToWrong)
            };
        }

        private readonly FindTextDialog _finder = new();
        private readonly AppViewModel _app = App.GetService<AppViewModel>();
        private WordProofreader? _proofreader;
        private OwnDictionary? _dict;
        private IEditableSection? _current;
        private string _fileName = string.Empty;
        private bool _isUpdated = false;

        public ITextEditor? Document { get; internal set; }

        private string _name = string.Empty;

        public string Name {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        private int _rating;

        public int Rating {
            get => _rating;
            set => SetProperty(ref _rating, value);
        }


        private string _author = string.Empty;

        public string Author {
            get => _author;
            set => SetProperty(ref _author, value);
        }

        private string _brief = string.Empty;

        public string Brief {
            get => _brief;
            set => SetProperty(ref _brief, value);
        }

        private string _cover = string.Empty;

        public string Cover {
            get => _cover;
            set => SetProperty(ref _cover, value);
        }

        private string _title = string.Empty;

        public string Title {
            get => _title;
            set {
                SetProperty(ref _title, value);
                _isUpdated = true;
            }
        }

        private ObservableCollection<IEditableSection> _items = [];

        public ObservableCollection<IEditableSection> Items {
            get => _items;
            set => SetProperty(ref _items, value);
        }

        private IEditableSection? _selectedItem;

        public IEditableSection? SelectedItem {
            get => _selectedItem;
            set => SetProperty(ref _selectedItem, value);
        }

        private ObservableCollection<WordItemViewModel> _wrongItems = [];

        public ObservableCollection<WordItemViewModel> WrongItems {
            get => _wrongItems;
            set => SetProperty(ref _wrongItems, value);
        }

        private WordItemViewModel? _selectedWord;

        public WordItemViewModel? SelectedWord {
            get => _selectedWord;
            set => SetProperty(ref _selectedWord, value);
        }



        public Visibility BasicVisible => IsBasic ? Visibility.Visible : Visibility.Collapsed;
        public Visibility CatalogVisible => !IsBasic ? Visibility.Visible : Visibility.Collapsed;

        private bool _isBasic = true;

        public bool IsBasic {
            get => _isBasic;
            set {
                _isBasic = value;
                OnPropertyChanged(nameof(BasicVisible));
                OnPropertyChanged(nameof(CatalogVisible));
            }
        }

        private bool _undoEnabled;

        public bool UndoEnabled {
            get => _undoEnabled;
            set => SetProperty(ref _undoEnabled, value);
        }

        private bool _redoEnabled;

        public bool RedoEnabled {
            get => _redoEnabled;
            set => SetProperty(ref _redoEnabled, value);
        }

        private bool _findOpen;

        public bool FindOpen {
            get => _findOpen;
            set => SetProperty(ref _findOpen, value);
        }

        private string _findText = string.Empty;

        public string FindText {
            get => _findText;
            set => SetProperty(ref _findText, value);
        }

        private string _replaceText = string.Empty;

        public string ReplaceText {
            get => _replaceText;
            set => SetProperty(ref _replaceText, value);
        }

        private Visibility _resetDictEnabled = Visibility.Collapsed;

        public Visibility ResetDictEnabled {
            get => _resetDictEnabled;
            set => SetProperty(ref _resetDictEnabled, value);
        }


        public ICommand OpenCommand { get; private set; }

        public ICommand DragCommand { get; private set; }

        public ICommand AppendFromFileCommand { get; private set; }
        public ICommand AppendFromPasteCommand { get; private set; }
        public ICommand SaveCommand { get; private set; }
        public ICommand SaveAsCommand { get; private set; }
        public ICommand CatalogCommand { get; private set; }
        public ICommand BasicCommand { get; private set; }
        public ICommand AddImageCommand { get; private set; }

        public ICommand CheckAllCommand { get; private set; }

        public ICommand EditCommand { get; private set; }
        public ICommand AddNewCommand { get; private set; }
        public ICommand CheckCommand { get; private set; }
        public ICommand PreviousCommand { get; private set; }
        public ICommand NextCommand { get; private set; }
        public ICommand RedoCommand { get; private set; }
        public ICommand UndoCommand { get; private set; }

        public ICommand SortCommand { get; private set; }
        public ICommand MoveTopCommand { get; private set; }
        public ICommand MoveBottomCommand { get; private set; }
        public ICommand MoveUpCommand { get; private set; }
        public ICommand MoveDownCommand { get; private set; }

        public ICommand DeleteCommand { get; private set; }
        public ICommand JumpToCommand { get; private set; }

        public ICommand SplitCommand { get; private set; }
        public ICommand FindCommand { get; private set; }
        public ICommand QuoteCommand { get; private set; }
        public ICommand ReplaceCommand { get; private set; }
        public ICommand RepairCommand { get; private set; }
        public ICommand EnterCommand { get; private set; }
        public ICommand ResetDictCommand { get; private set; }

        public ICommand ConfirmFindCommand { get; private set; }
        public ICommand FindBackCommand { get; private set; }
        public ICommand ConfirmReplaceCommand { get; private set; }
        public ICommand CopyWordCommand { get; private set; }
        public ICommand DeleteWordCommand { get; private set; }

        public ICommand WordProofreadCommand { get; private set; }
        public ICommand FormatProofreadCommand { get; private set; }
        public ICommand JumpToWrongCommand { get; private set; }
        private async void TapResetDict()
        {
            var old = _dict;
            _dict = null;
            if (!await LoadDictionaryAsync())
            {
                _dict = old;
                return;
            }
            await _app.ConfirmAsync("重新载入字典完成!");
        }

        private async void TapOpen()
        {
            var doc = await DeserializeOpen(true);
            if (doc is null)
            {
                return;
            }
            Deserialize(doc);
        }

        private async void TapDrag(IEnumerable<IStorageItem>? items)
        {
            if (items is null || !items.Any())
            {
                return;
            }
            var doc = await LoadFile(items.First().Path, true);
            if (doc is null)
            {
                return;
            }
            Deserialize(doc);
        }

        private async Task<INovelDocument?> DeserializeOpen(bool isOpen = false)
        {
            var picker = new FileOpenPicker(_app.AppWindowId);
            picker.FileTypeFilter.Add(".npk");
            picker.FileTypeFilter.Add(".txt");
            picker.FileTypeFilter.Add(".epub");
            picker.FileTypeFilter.Add(".umd");
            var file = await picker.PickSingleFileAsync();
            if (file is null)
            {
                return null;
            }
            return await LoadFile(file.Path, isOpen);
        }

        private async Task<INovelDocument?> LoadFile(string filePath, bool isOpen = true)
        {
            if (isOpen)
            {
                _fileName = filePath;
            }
            INovelReader? reader = null;
            var extension = Path.GetExtension(filePath);
            using var fs = File.OpenRead(filePath);
            if (extension == ".txt")
            {
                var dialog = new ChapterMatchDialog();
                _ = dialog.ViewModel.LoadAsync(filePath, fs);
                var res = await _app.OpenDialogAsync(dialog);
                if (res == ContentDialogResult.None)
                {
                    return null;
                }
                return dialog.ViewModel.Read(res);
            }
            else if (extension == ".umd")
            {
                reader = new UmdReader(fs);
            }
            else if (extension == ".epub")
            {
                reader = new EPubReader(fs);
            }
            else if (extension == ".npk")
            {
                if (!await LoadDictionaryAsync())
                {
                    return null;
                }
                reader = new OwnReader(fs, new OwnEncoding(_dict!));
            }
            var doc = reader?.Read();
            reader?.Dispose();
            return doc;
        }

        private async void TapAppendFromFile()
        {
            SaveSection(_current);
            var doc = await DeserializeOpen();
            if (doc is null)
            {
                return;
            }
            DeserializeAppend(doc);
        }

        private async void TapAppendFromPaste()
        {
            SaveSection(_current);
            var package = Clipboard.GetContent();
            if (!package.Contains(StandardDataFormats.Text))
            {
                _app.ToastAsync("剪切板不能存在文本");
                return;
            }
            var text = await package.GetTextAsync();
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(text));
            var dialog = new ChapterMatchDialog();
            _ = dialog.ViewModel.LoadAsync(ms, Encoding.UTF8);
            var res = await _app.OpenDialogAsync(dialog);
            if (res == ContentDialogResult.None)
            {
                return;
            }
            DeserializeAppend(dialog.ViewModel.Read(res));
        }

        private async void TapSaveAs()
        {
            if (Items.Count == 0)
            {
                return;
            }
            var picker = new FileSavePicker(_app.AppWindowId);
            picker.FileTypeChoices.Add("书籍", [".npk"]);
            picker.FileTypeChoices.Add("TXT书籍", [".txt"]);
            picker.FileTypeChoices.Add("EPUB书籍", [".epub"]);
            picker.DefaultFileExtension = ".npk";
            picker.SuggestedFileName = Name;
            if (!string.IsNullOrWhiteSpace(_fileName))
            {
                picker.SuggestedFolder = Path.GetDirectoryName(_fileName) ?? string.Empty;
            }
            var file = await picker.PickSaveFileAsync();
            if (file is null) 
            {
                return;
            }
            SaveAsFile(file.Path);
        }
        private async void TapSave()
        {
            if (Items.Count == 0)
            {
                return;
            }
            
            if (string.IsNullOrEmpty(_fileName))
            {
                TapSaveAs();
                return;
            }
            if (await _app.ConfirmAsync($"是否覆盖《{Path.GetFileName(_fileName)}》"))
            {
                SaveAsFile(_fileName);
                return;
            }
            TapSaveAs();
        }

        private async void SaveAsFile(string fileName)
        {
            SaveSection(_current);
            if (string.IsNullOrEmpty(fileName))
            {
                return;
            }
            INovelWriter? writer = null;
            var extension = Path.GetExtension(fileName);
            if (extension == ".txt")
            {
                writer = new TxtWriter(Serialize());
            }
            else if (extension == ".epub")
            {
                writer = new EPubWriter(Serialize());
            }
            else if (extension == ".npk")
            {
                if (!await LoadDictionaryAsync())
                {
                    return;
                }
                writer = new OwnWriter(Serialize(), new OwnEncoding(_dict!));
            }
            if (writer is null)
            {
                return;
            }
            using var fs = File.Create(fileName);
            writer.Write(fs);
            _fileName = fileName;
            await _app.ConfirmAsync("保存成功");
        }
        private void TapBasic()
        {
            IsBasic = true;
        }
        private void TapCatalog()
        {
            IsBasic = false;
            if (_current is not null)
            {
                return;
            }
            if (Items.Count == 0)
            {
                Items.Add(new ChapterItemViewModel(this));
            }
            EditSection(Items[0]);
        }

        private void TapEdit(IEditableSection? model)
        {
            model ??= SelectedItem;
            if (model is null)
            {
                return;
            }
            EditSection(model);
        }

        private async void TapSplit()
        {
            if (Document is null || _current is null)
            {
                return;
            }
            if (!await _app.ConfirmAsync("是否从选中位置进行拆分章节？"))
            {
                return;
            }
            var chapter = new ChapterItemViewModel(this)
            {
                RawText = Document.Split()
            };
            SaveSection();
            var i = Items.IndexOf(_current);
            if (i < 0 || i >= Items.Count - 1)
            {
                Items.Add(chapter);
            } else
            {
                Items.Insert(i + 1, chapter);
            }
        }

        private void TapFindBack()
        {
            if (string.IsNullOrWhiteSpace(FindText))
            {
                return;
            }
            Document?.FindBack(FindText);
        }
        private void TapConfirmFind()
        {
            if (string.IsNullOrWhiteSpace(FindText))
            {
                return;
            }
            Document?.FindNext(FindText);
        }
        private async void TapConfirmReplace()
        {
            if (Document is null || string.IsNullOrWhiteSpace(FindText))
            {
                return;
            }
            Document.Text = Document.Text.Replace(FindText, ReplaceText);
            await _app.ConfirmAsync("替换完成");
        }
        private void TapFind()
        {
            FindOpen = !FindOpen;
        }

        private void TapQuote()
        {
            if (Document is null)
            {
                return;
            }
            var source = Document.Text;
            var start = Document.SelectionStart;
            var end = start + Document.SelectionLength;
            if (start == end)
            {
                end = source.IndexOf(Document.NewLine, start + 1);
                if (end == -1)
                {
                    end = source.Length;
                }
            }
            var text = source[start..end].Trim();
            if (EncodingBuilder.IsQuote(text[0]))
            {
                text = text[1..];
            }
            if (EncodingBuilder.IsQuote(text[^1]))
            {
                text = text[..^1];
            }
            Document.Text = $"{source[..start]}“{text}”{source[end..]}";
        }

        private async void TapWordProofread()
        {
            if (Document is null || _proofreader is null || !await _app.ConfirmAsync("是否使用校对功能进行修复字词错误？"))
            {
                return;
            }
            Document.Text = _proofreader.Proofreading(Document.Text);
        }

        private async void TapFormatProofread()
        {
            if (Document is null || !await _app.ConfirmAsync("是否使用校对功能进行修复段落、字符错误？"))
            {
                return;
            }
            var proofreader = new TextFormatProofreader();
            Document.Text = proofreader.Proofreading(Document.Text);
        }

        private async void TapJumpToWrong()
        {
            if (Document is null)
            {
                return;
            }
            foreach (var item in WrongItems)
            {
                Document.Unselect();
                if (Document.FindNext(item.Word))
                {
                    return;
                }
            }
            foreach (var item in Items)
            {
                if (!item.IsWrong || item == _current)
                {
                    continue;
                }
                EditSection(item);
                return;
            }
            await _app.ConfirmAsync("没有错误了！");
        }

        private void TapEnter()
        {
            if (Document is null)
            {
                return;
            }
            Document.AddNewLine();
        }

        private async void TapReplace()
        {
            if (!IsBasic)
            {
                TapFind();
                return;
            }
            SaveSection();
            var picker = _finder;
            var model = picker.ViewModel;
            model.Load(this);
            var res = await _app.OpenDialogAsync(picker);
            if (res == ContentDialogResult.None || !model.IsValid)
            {
                return;
            }
            if (res == ContentDialogResult.Secondary)
            {
                JumpTo(model.SelectedItem ?? model.Items.FirstOrDefault());
                return;
            }
            var matcher = model.Matcher;
            if (model.Items.Count > 0)
            {
                ReplaceSelected(matcher, model.Items);
                model.Items.Clear();
            } else
            {
                ReplaceAll(matcher);
            }
            LoadSection(_current);
            await _app.ConfirmAsync("替换完成");
        }

        private void ReplaceSelected(ITextMatcher matcher, IEnumerable<MatchItemViewModel> items)
        {
            foreach (var item in items.Reverse())
            {
                if (item.Section is not ChapterItemViewModel target)
                {
                    continue;
                }
                var index = target.Items.IndexOf(item.Source);
                if (index < 0)
                {
                    index = item.LineIndex;
                }
                if (target.Items[index] is not INovelTextBlock t || !matcher.TryReplace(t.Text, out var res))
                {
                    continue;
                }
                if (string.IsNullOrWhiteSpace(res))
                {
                    target.Items.RemoveAt(index);
                }
                else
                {
                    target.Items[index] = new NovelTextBlock(res);
                }
                
            }
        }

        private void ReplaceAll(ITextMatcher matcher)
        {
            foreach (var item in Items)
            {
                if (item is not ChapterItemViewModel c)
                {
                    continue;
                }
                for (var i = c.Items.Count - 1; i >= 0; i--)
                {
                    if (c.Items[i] is not INovelTextBlock t || !matcher.TryReplace(t.Text, out var res))
                    {
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(res))
                    {
                        c.Items.RemoveAt(i);
                    } else
                    {
                        c.Items[i] = new NovelTextBlock(res);
                    }
                }
            }
        }

        private async void JumpTo(MatchItemViewModel? arg)
        {
            if (arg is null || arg.Section is not ChapterItemViewModel v || !Items.Contains(v))
            {
                return;
            }
            IsBasic = false;
            var model = v;
            LoadSection(model);
            var position = 0;
            foreach (var item in model.Items)
            {
                if (item == arg.Source)
                {
                    break;
                }
                position += TextExtension.Indent.Length + 1;
                if (item is INovelTextBlock t)
                {
                    position += t.Text.Length;
                }
            }
            await Task.Delay(100);
            Document?.Select(position + arg.MatchBegin, arg.MatchLength);
        }

        private async void TapRepair()
        {
            SaveSection(_current);
            if (!await _app.ConfirmAsync("确定对章节序号进行修复？"))
            {
                return;
            }
            var index = 1;
            var lastIsVolume = true;
            foreach (var item in Items)
            {
                if (ConverterHelper.IsVolume(item))
                {
                    lastIsVolume = true;
                    continue;
                }
                var match = ChapterOrderRegex().Match(item.Title);
                if (!match.Success)
                {
                    continue;
                }
                if (!ChineseMath.TryParse(match.Groups[1].Value.Trim(), out var result))
                {
                    await _app.ConfirmAsync($"[{item.Title}]无法识别");
                    return;
                }
                if (lastIsVolume && result == 1)
                {
                    index = (int)result;
                }
                var title = $"第{ChineseMath.Format(index)}章";
                if (match.Length < item.Title.Length)
                {
                    title = $"{title} {item.Title[match.Length..]}";
                }
                item.Title = title;
                index++;
                lastIsVolume = false;
            }
            if (_current is not null)
            {
                Title = _current.Title;
            }
            await _app.ConfirmAsync($"修复成功");
        }
        private void SaveSection()
        {
            if (_current is null)
            {
                return;
            }
            _isUpdated = true;
            SaveSection(_current);
        }
        private void SaveSection(IEditableSection? section)
        {
            if (!_isUpdated || section is null || Document is null)
            {
                return;
            }
            section.Title = Title.Trim();
            section.IsWrong = false;
            if (section is ChapterItemViewModel o)
            {
                o.Text = Document.Text;
            }
            _isUpdated = false;
        }

        private async void EditSection(IEditableSection model)
        {
            if (_current == model)
            {
                return;
            }
            SaveSection(_current);
            LoadSection(model);
            await Task.Delay(100);
            Document?.ScrollTo(0);
            Document?.ResetUndo();
            UndoEnabled = false;
            RedoEnabled = false;
            _isUpdated = false;
            if (model.IsWrong)
            {
                TapCheck();
            }
        }

        private void LoadSection(IEditableSection model)
        {
            _current = model;
            Title = _current.Title;
            Document!.Text = _current is ChapterItemViewModel o ? o.Text : string.Empty;
            WrongItems.Clear();
            _isUpdated = false;
        }

        private async Task<bool> LoadDictionaryAsync()
        {
            if (_dict is not null)
            {
                return true;
            }
            var picker = new FileOpenPicker(_app.AppWindowId);
            picker.FileTypeFilter.Add(".bin");
            picker.FileTypeFilter.Add(".dict");
            picker.FileTypeFilter.Add(".txt");
            var file = await picker.PickSingleFileAsync();
            if (file is null)
            {
                return false;
            }
            using var fs = File.OpenRead(file.Path);
            _dict = OwnDictionary.OpenFile(fs);
            _proofreader = new WordProofreader();
            _proofreader.AppendFile(fs);
            ResetDictEnabled = Visibility.Visible;
            return true;
        }


        private async void TapCheckAll()
        {
            if (!await LoadDictionaryAsync())
            {
                return;
            }
            if (!await CheckTextAsync(Name))
            {
                return;
            }
            if (!await CheckTextAsync(Author))
            {
                return;
            }
            if (!await CheckTextAsync(Brief))
            {
                return;
            }
            foreach (var item in Items)
            {
                item.IsWrong = !CheckText(item.Title);
                if (item.IsWrong)
                {
                    continue;
                }
                if (item is ChapterItemViewModel o)
                {
                    foreach (var it in o.Items)
                    {
                        if (it is INovelTextBlock t)
                        {
                            item.IsWrong = !CheckText(t.Text);
                            if (item.IsWrong)
                            {
                                break;
                            }
                        }
                    }
                }
            }
            await _app.ConfirmAsync("检测完成");
        }
        private bool CheckText(string text)
        {
            return !text.Where(i => !_dict!.TrySerialize(i, out _)).Any();
        }
        private async Task<bool> CheckTextAsync(string text)
        {
            var res = text.Where(i => !_dict!.TrySerialize(i, out _)).Distinct().ToArray();
            if (res.Length > 0)
            {
                await _app.ConfirmAsync(new string(res), "以下字词不支持");
                return false;
            }
            return true;
        }

        private async void TapCopyWord()
        {
            var arg = SelectedWord;
            if (arg is null)
            {
                return;
            }
            var package = new DataPackage();
            package.SetText(arg.Word);
            Clipboard.SetContent(package);
            await _app.ConfirmAsync("已复制");
        }

        private async void TapDeleteWord()
        {
            var arg = SelectedWord;
            if (arg is null || !await _app.ConfirmAsync($"确定删除[{arg.Word}]?"))
            {
                return;
            }
            if (_current is null || _isUpdated)
            {
                Title = Title.Replace(arg.Word, string.Empty);
                Document!.Text = Document.Text.Replace(arg.Word, string.Empty);
            } else
            {
                Title = _current.Title.Replace(arg.Word, string.Empty);
                Document!.Text = _current is ChapterItemViewModel o ? o.Text.Replace(arg.Word, string.Empty) : string.Empty;
            }
            WrongItems.Remove(arg);
            SelectedWord = null;
            await _app.ConfirmAsync("已删除");
        }

        private async void TapJumpTo(WordItemViewModel? arg)
        {
            var word = arg?.Word;
            if (string.IsNullOrWhiteSpace(word) || Document is null)
            {
                return;
            }
            if (FindOpen)
            {
                FindText = word;
            }
            await Task.Delay(100);
            if (Document.FindNext(word))
            {
                return;
            }
            var res = await _app.ConfirmAsync($"找不到下一个[{word}]，是否从头开始找？");
            if (res)
            {
                Document.Unselect();
                Document.FindNext(word);
            }
        }

        private async void TapCheck()
        {
            if (Document is null)
            {
                return;
            }
            if (!await LoadDictionaryAsync())
            {
                return;
            }
            var res = _current is null || _isUpdated ? CheckFromEdit() : CheckFromSource();
            WrongItems.Clear();
            foreach (var item in res)
            {
                WrongItems.Add(new WordItemViewModel(item));
            }
            if (WrongItems.Count == 0)
            {
                return;
            }
            if (_proofreader is null || !await _app.ConfirmAsync("是否使用校对功能进行修复？"))
            {
                TapJumpTo(WrongItems[0]);
                return;
            }
            Title = _proofreader.Proofreading(Title);
            Document.Text = _proofreader.Proofreading(Document.Text);
        }

        private IEnumerable<char> CheckFromSource()
        {
            var model = _current;
            var res = new HashSet<char>();
            foreach (var item in model!.Title)
            {
                if (_dict!.TrySerialize(item, out _))
                {
                    continue;
                }
                res.Add(item);
            }
            if (model is ChapterItemViewModel c)
            {
                foreach (var block in c.Items)
                {
                    if (block is INovelTextBlock t)
                    {
                        foreach (var item in t.Text)
                        {
                            if (_dict!.TrySerialize(item, out _))
                            {
                                continue;
                            }
                            res.Add(item);
                        }
                    }
                }
            }
            return res;
        }

        private IEnumerable<char> CheckFromEdit()
        {
            var res = new HashSet<char>();
            foreach (var item in Title)
            {
                if (_dict!.TrySerialize(item, out _))
                {
                    continue;
                }
                res.Add(item);
            }
            foreach (var item in Document!.Text)
            {
                if (_dict!.TrySerialize(item, out _))
                {
                    continue;
                }
                res.Add(item);
            }
            return res;
        }

        private void TapSort(DragItemsResult? data)
        {
            if (data is null || data.ItemsIndex.Length == 0)
            {
                return;
            }
            var from = data.ItemsIndex[0];
            var to = data.TargetIndex;
            if (to < 0)
            {
                to = 0;
            } 
            else if (to >= Items.Count)
            {
                to = Items.Count - 1;
            }
            Items.Move(from, to);
        }

        private void TapAddNew(IEditableSection? arg)
        {
            var i = 0;
            if (arg is null)
            {
                Items.Add(new ChapterItemViewModel(this));
                i = Items.Count - 1;
            }
            else
            {
                i = Items.IndexOf(arg);
                Items.Insert(i, new ChapterItemViewModel(this));
            }
            EditSection(Items[i]);
        }

        private void TapMoveTop(IEditableSection? arg)
        {
            arg ??= SelectedItem;
            if (arg is null)
            {
                return;
            }
            Items.MoveToFirst(Items.IndexOf(arg));
        }

        private void TapMoveBottom(IEditableSection? arg)
        {
            arg ??= SelectedItem;
            if (arg is null)
            {
                return;
            }
            Items.MoveToLast(Items.IndexOf(arg));
        }

        private void TapMoveUp(IEditableSection? arg)
        {
            arg ??= SelectedItem;
            if (arg is null)
            {
                return;
            }
            Items.MoveUp(Items.IndexOf(arg));
        }
        private void TapMoveDown(IEditableSection? arg)
        {
            arg ??= SelectedItem;
            if (arg is null)
            {
                return;
            }
            Items.MoveDown(Items.IndexOf(arg));
        }

        private void TapDelete(IEditableSection? arg)
        {
            arg ??= SelectedItem;
            if (arg is null)
            {
                return;
            }
            var i = Items.IndexOf(arg);
            if (Items.Count <= 1)
            {
                _current!.Title = Title = string.Empty;
                Document!.Text = string.Empty;
                return;
            }
            Items.RemoveAt(i);
            if (_current != arg)
            {
                return;
            }
            if (Items.Count > i)
            {
                EditSection(Items[i]);
            } else
            {
                EditSection(Items[i - 1]);
            }
        }

        public void TapPrevious()
        {
            var i = _current is null ? Items.Count : Items.IndexOf(_current);
            if (i <= 0)
            {
                return;
            }
            EditSection(SelectedItem = Items[i - 1]);
        }

        public void TapNext()
        {
            var i = _current is null ? Items.Count : Items.IndexOf(_current);
            if (i > Items.Count - 2)
            {
                return;
            }
            EditSection(SelectedItem = Items[i + 1]);
        }

        public void TapRedo()
        {
            Document?.Redo();
        }

        public void TapUndo()
        {
            Document?.Undo();
        }

        private void TapAddImage()
        {
            //if (Document is null)
            //{
            //    return;
            //}
            //var picker = new FileOpenPicker();
            //picker.FileTypeFilter.Add(".jpg");
            //picker.FileTypeFilter.Add(".jpeg");
            //picker.FileTypeFilter.Add(".png");
            //_app.InitializePicker(picker);
            //var file = await picker.PickSingleFileAsync();
            //if (file is null)
            //{
            //    return;
            //}
            //var input = await file.OpenReadAsync();
            //Document.Selection.TypeText("\n");
            //Document.Selection.InsertImage(0, 0, 0, VerticalCharacterAlignment.Baseline, file.DisplayName, input);
            //Document.Selection.Move(TextRangeUnit.Paragraph, 1);
            //Document.Selection.TypeText("\n");
        }

        internal void OnTextChanged()
        {
            if (Document is null)
            {
                return;
            }
            UndoEnabled = Document.CanUndo;
            RedoEnabled = Document.CanRedo;
            _isUpdated = true;
        }

        private void Deserialize(INovelDocument doc)
        {
            Name = doc.Name;
            Author = doc.Author;
            Brief = doc.Brief;
            Rating = doc.Rating / 2;
            Cover = doc.Cover?.ToBase64String();
            _current = null;
            Document!.Text = Title = string.Empty;
            Items.Clear();
            DeserializeAppend(doc);
        }

        private void DeserializeAppend(INovelDocument doc)
        {
            foreach (var item in doc.Items)
            {
                if (!string.IsNullOrWhiteSpace(item.Name))
                {
                    Items.Add(new ChapterItemViewModel(this)
                    {
                        Title = item.Name,
                    });
                }
                foreach (var it in item)
                {
                    var next = new ChapterItemViewModel(this)
                    {
                        Title = it.Title,
                        Items = it.Items
                    };
                    next.Update();
                    Items.Add(next);
                }
            }
        }

        private INovelDocument Serialize()
        {
            var res = new RichDocument(Name)
            {
                Author = Author,
                Rating = (byte)Math.Min(Rating * 2, 10),
                Brief = Brief
            };
            foreach (var item in Items)
            {
                if (item is VolumeItemViewModel v)
                {
                    res.Add(new NovelVolume(v.Title));
                    continue;
                }
                if (item is ChapterItemViewModel c)
                {
                    if (c.Items.Count == 0)
                    {
                        res.Add(new NovelVolume(c.Title));
                        continue;
                    }
                    res.Add(new NovelSection(c.Title, c.Items));
                }
            }
            return res;
        }

        public Task FindAsync(IAsyncObservableCollection<MatchItemViewModel> items, ITextMatcher matcher)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i] is not ChapterItemViewModel item)
                {
                    continue;
                }
                for (int j = 0; j < item.Items.Count; j++)
                {
                    if (item.Items[j] is not INovelTextBlock line)
                    {
                        continue;
                    }
                    if (matcher.TryMatch(line.Text, out var index, out var length))
                    {
                        items.Add(new MatchItemViewModel(line, index, length)
                        {
                            Header = item.Title,
                            Section = item,
                            SectionIndex = i,
                            LineIndex = j
                        });
                    }
                }
            }
            return Task.CompletedTask;
        }

        [GeneratedRegex(@"^第\s*([0-9零一二三四五六七八九十百千]{1,10})\s*章\s*·?")]
        private static partial Regex ChapterOrderRegex();

        
    }
}
