$ErrorActionPreference='Stop'
. "$PSScriptRoot/cecil.ps1"
$passed=0
function Check-Contract([bool]$ok,[string]$label) {
    if(!$ok){throw "Native contract mismatch: $label"}
    $script:passed++
    Write-Output "PASS $label"
}
$graph=$a.MainModule.GetType('GraphUtils').Methods | Where-Object Name -eq 'TryAcceptAll' | Select-Object -First 1
Check-Contract ($graph.Body.Instructions[-2].OpCode.Name -eq 'sub') 'native placement returns requested amount minus placed amount'
$buy=$a.MainModule.GetType('PlayerStore').Methods | Where-Object Name -eq 'BuyItem' | Select-Object -First 1
$instructions=@($buy.Body.Instructions)
$callback=-1;$debit=-1;$move=-1
for($i=0;$i -lt $instructions.Count;$i++) {
    $operand=[string]$instructions[$i].Operand
    if($operand -match 'PlayerStore::OnItemBought\('){$callback=$i}
    if($instructions[$i].OpCode.Name -eq 'stfld' -and $operand -match 'PlayerStore::playerCash'){$debit=$i}
    if($operand -match 'PlayerStore::MoveDealItemToInventory\('){$move=$i}
}
Check-Contract ($callback -ge 0 -and $callback -lt $debit -and $debit -lt $move) 'native receipt callback precedes debit and transfer; postfix accounting required'
$store=$a.MainModule.GetType('PlayerStore')
Check-Contract (@(($store.Fields|Where-Object Name -eq 'modData').CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'ES3Serializable'}).Count -eq 1) 'per-save modData is serialized'
foreach($field in 'futurStoreClientIdQueue','futurStoreClientDayQueue') {
    Check-Contract (@(($store.Fields|Where-Object Name -eq $field).CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'ES3Serializable'}).Count -eq 1) "$field is serialized"
}
Check-Contract (@(($store.Fields|Where-Object Name -eq 'currentClientInstance').CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'ES3NonSerializable'}).Count -eq 1) 'active customer is not serialized'
$manager=$a.MainModule.GetType('StoreClientManager')
Check-Contract (@(($manager.Fields|Where-Object Name -eq 'clientStack').CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'ES3NonSerializable'}).Count -eq 1) 'today customer queue is not serialized'
$phone=$a.MainModule.GetType('StorePhoneClient').Methods|Where-Object Name -eq 'ShownInPhoneBook'|Select-Object -First 1
Check-Contract (@($phone.Body.Instructions|Where-Object {[string]$_.Operand -match 'dialedBefore'}).Count -gt 0) 'quickdial requires dialedBefore'
$panel=$a.MainModule.GetType('PaperUIManager')
foreach($method in 'CloseAllPaperUI','CloseAllPaperUIForSleep') {
    Check-Contract (@($panel.Methods|Where-Object {$_.Name -eq $method -and $_.IsPublic}).Count -eq 1) "$method is a real public native close route"
}
$nativeCard=$a.MainModule.GetType('MiscItemDirectory/<>c').Methods|Where-Object Name -match 'CardChem.*_2$'|Select-Object -First 1
Check-Contract (@($nativeCard.Body.Instructions|Where-Object {[string]$_.Operand -match 'PaperUIManager::OpenChemCard'}).Count -eq 1) 'native chemistry card uses the chemistry-card panel'
$trade=$a.MainModule.GetType('NegociationUIManager').Methods|Where-Object Name -eq 'BuyMultipleItem'|Select-Object -First 1
$calls=@($trade.Body.Instructions | Where-Object {$_.OpCode.Name -match '^call'} | ForEach-Object {[string]$_.Operand})
$purchaseCall=[Array]::FindIndex($calls,[Predicate[string]]{param($x)$x -match 'PlayerStore::BuyItem\('})
$acceptedCall=[Array]::FindIndex($calls,[Predicate[string]]{param($x)$x -match 'StoreClient::OnDealAccepted\('})
Check-Contract ($purchaseCall -ge 0 -and $acceptedCall -gt $purchaseCall) 'native batch UI purchases goods before deal-accepted refill'
$cooldown=$manager.Methods|Where-Object Name -eq 'TryAddClient'|Select-Object -First 1
Check-Contract (@($cooldown.Body.Instructions|Where-Object {[string]$_.Operand -match 'IsClientOnCooldown'}).Count -gt 0) 'optional client insertion would reject saved cooldown'
Check-Contract (@(($manager.Fields|Where-Object Name -eq 'clientTracker').CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'ES3Serializable'}).Count -eq 1) 'native customer cooldown survives reload'
$future=$store.Methods|Where-Object Name -eq 'HandleFutureClientQueue'|Select-Object -First 1
Check-Contract (@($future.Body.Instructions|Where-Object {[string]$_.Operand -match 'StoreClientManager::AddClient\('}).Count -eq 1) 'native scheduled deliveries bypass optional-client cooldown'
$decode=$a.MainModule.GetType('SaveManager').Methods|Where-Object Name -eq 'DecodeNodesInternal'|Select-Object -First 1
Check-Contract (@($decode.Body.Instructions|Where-Object {[string]$_.Operand -match 'GameInventory::UncheckedAccept'}).Count -gt 0) 'native load restores carton children without packing-only insertion rule'
Check-Contract (@($decode.Body.Instructions|Where-Object {[string]$_.Operand -match 'GameItem::set_state'}).Count -gt 0) 'native load restores saved seal and counterfeit tags'
$encode=$a.MainModule.GetType('SaveManager').Methods|Where-Object Name -eq 'EncodeNode'|Select-Object -First 1
Check-Contract (@($encode.Body.Instructions|Where-Object {[string]$_.Operand -match 'SaveItemNode::itemState'}).Count -gt 0) 'native save includes seal and counterfeit tags'
$open=$a.MainModule.GetType('ItemMouseDoubleClickHandler').Methods|Where-Object Name -eq 'OpenContentAction'|Select-Object -First 1
Check-Contract $open.IsPublic 'native open-content action is callable by the mod'
Check-Contract (@($open.Body.Instructions|Where-Object {[string]$_.Operand -match 'GameItem::RestoreContentWindowPosition'}).Count -eq 1) 'native content open restores per-item position'
$hide=$a.MainModule.GetType('PixelWindow').Methods|Where-Object Name -eq 'Hide'|Select-Object -First 1
Check-Contract (@($hide.Body.Instructions|Where-Object {[string]$_.Operand -match 'GameItem::RememberContentWindowPositionIfMine'}).Count -eq 1) 'native content hide remembers per-item position'
Check-Contract (@(($store.Fields|Where-Object Name -eq 'contentWindowPositions').CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'ES3Serializable'}).Count -eq 1) 'native per-item window positions persist in save files'
Write-Output "TOTAL $passed native IL/serialization contract checks passed"
